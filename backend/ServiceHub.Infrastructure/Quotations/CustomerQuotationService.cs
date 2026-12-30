using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.Quotations;
using ServiceHub.Domain.Quotations;
using ServiceHub.Domain.ServiceRequests;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Quotations;

/// <summary>Provides owner-scoped customer quotation views and decisions.</summary>
public sealed class CustomerQuotationService(ServiceHubDbContext db, TimeProvider timeProvider) : ICustomerQuotations
{
    /// <inheritdoc />
    public Task<CustomerQuotationInfo> AcceptAsync(string userId, Guid quotationId, CancellationToken ct) =>
        ChangeAsync(userId, quotationId, (context, now) =>
        {
            var actions = context.Actions(now);
            if (!actions.CanAccept)
                throw Conflict(actions.AcceptBlockedReason ?? "This quotation can no longer be accepted.");
            context.Quotation.Accept(userId, actions.CreditIfAcceptedNow, now);
            return Task.CompletedTask;
        }, ct);

    /// <inheritdoc />
    public Task<CustomerQuotationInfo> RejectAsync(string userId, Guid quotationId, CancellationToken ct) =>
        ChangeAsync(userId, quotationId, async (context, now) =>
        {
            if (!context.Actions(now).CanReject)
                throw Conflict("This quotation can no longer be rejected.");
            var quotation = context.Quotation;
            quotation.Reject(userId, now);
            if (context.InspectionFee > 0 && quotation.InspectionPayment is null)
                db.InspectionPayments.Add(InspectionPayment.Create(
                    Guid.NewGuid(), quotation.Id, context.InspectionFee, InspectionPaymentReason.Rejected, now));
            var assignments = await db.InspectionAssignments
                .Where(item => item.ServiceRequestId == quotation.ServiceRequestId
                    && item.ProfessionalProfileId == quotation.ProfessionalProfileId
                    && item.Status == InspectionAssignmentStatus.Assigned)
                .ToListAsync(ct);
            foreach (var assignment in assignments)
                assignment.Release(now);
        }, ct);

    /// <inheritdoc />
    public Task<CustomerQuotationInfo> DecideLaterAsync(string userId, Guid quotationId, CancellationToken ct) =>
        ChangeAsync(userId, quotationId, (context, now) =>
        {
            if (!context.Actions(now).CanDecideLater)
                throw Conflict("Decide Later is available once, for an open inspected quotation with an inspection fee.");
            db.InspectionPayments.Add(InspectionPayment.Create(
                Guid.NewGuid(), context.Quotation.Id, context.InspectionFee,
                InspectionPaymentReason.DecideLater, now));
            return Task.CompletedTask;
        }, ct);

    /// <inheritdoc />
    public Task<CustomerQuotationInfo> MarkInspectionPaidAsync(string userId, Guid quotationId, CancellationToken ct) =>
        ChangeAsync(userId, quotationId, (context, now) =>
        {
            if (context.Quotation.InspectionPayment?.TryMarkPaidByCustomer(userId, now) != true)
                throw Conflict("There is no unpaid inspection fee to report for this quotation.");
            return Task.CompletedTask;
        }, ct);

    /// <inheritdoc />
    public async Task<Page<CustomerQuotationInfo>> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var owned = Owned(userId).TagWith("CustomerQuotation.ListOwned");
        var total = await owned.CountAsync(ct);
        var offset = ((long)page.PageNumber - 1) * page.PageSize;
        var rows = offset >= total
            ? []
            : await Project(owned.OrderByDescending(item => item.ServiceRequest.CreatedAt)
                .ThenByDescending(item => item.ServiceRequestId)
                .ThenByDescending(item => item.SubmittedAt)
                .ThenByDescending(item => item.Id))
                .Skip((int)offset).Take(page.PageSize).ToListAsync(ct);
        return new Page<CustomerQuotationInfo>(rows.Select(row => ToInfo(row, timeProvider.GetUtcNow())).ToArray(), page.PageNumber, page.PageSize, total);
    }

    /// <inheritdoc />
    public async Task<CustomerQuotationInfo> GetAsync(string userId, Guid quotationId, CancellationToken ct)
    {
        var row = await Project(Owned(userId).TagWith("CustomerQuotation.GetOwned")
                .Where(item => item.Id == quotationId))
            .SingleOrDefaultAsync(ct);
        return row is null ? throw QuotationExceptions.NotOwned() : ToInfo(row, timeProvider.GetUtcNow());
    }

    /// <inheritdoc />
    public async Task<CustomerQuotationDashboard> GetDashboardAsync(string userId, CancellationToken ct)
    {
        var requests = db.ServiceRequests.AsNoTracking()
            .TagWith("CustomerQuotation.Dashboard")
            .Where(item => item.CustomerProfile.UserId == userId);
        var total = await requests.CountAsync(ct);
        var open = await requests.CountAsync(item => item.Status == ServiceRequestStatus.Open, ct);
        var withQuotations = await requests.CountAsync(item => item.Quotations.Any(), ct);
        var quotationCount = await Owned(userId).TagWith("CustomerQuotation.DashboardCount").CountAsync(ct);
        return new(total, open, withQuotations, quotationCount);
    }

    private IQueryable<Quotation> Owned(string userId) =>
        db.Quotations.AsNoTracking()
            .Where(item => item.ServiceRequest.CustomerProfile.UserId == userId);

    private IQueryable<QuotationRow> Project(IQueryable<Quotation> quotations) =>
        from quotation in quotations
        join user in db.Users.AsNoTracking() on quotation.ProfessionalProfile.UserId equals user.Id
        select new QuotationRow(
            quotation.Id, quotation.ServiceRequestId, quotation.ServiceRequest.Service.Name,
            quotation.ServiceRequest.Description,
            quotation.ServiceRequest.RequestType == ServiceRequestType.NeedsInspection,
            user.FullName, quotation.ProfessionalProfileId,
            db.ProfessionalServices
                .Where(service => service.ProfessionalProfileId == quotation.ProfessionalProfileId
                    && service.ServiceId == quotation.ServiceRequest.ServiceId)
                .Select(service => (int?)service.ExperienceYears)
                .SingleOrDefault(),
            quotation.OriginalAmount,
            quotation.Description, quotation.Status, quotation.SubmittedAt, quotation.ExpiresAt,
            quotation.InspectionIsPaid, quotation.InspectionFeeSnapshot,
            quotation.ServiceRequest.Status,
            db.InspectionRecords.Any(record =>
                record.InspectionAssignment.ServiceRequestId == quotation.ServiceRequestId
                && record.InspectionAssignment.ProfessionalProfileId == quotation.ProfessionalProfileId),
            db.Quotations.Any(other => other.ServiceRequestId == quotation.ServiceRequestId
                && other.Id != quotation.Id && other.Status == QuotationStatus.Accepted),
            quotation.DecidedAt, quotation.AgreedAmount, quotation.InspectionCreditAmount,
            quotation.InspectionPayment);

    private static CustomerQuotationInfo ToInfo(QuotationRow row, DateTimeOffset now) =>
        new(row.Id, row.RequestId, row.ServiceName, row.RequestDescription, row.RequiresInspection,
            row.ProfessionalName, row.ProfessionalProfileId, row.ProfessionalExperienceYears,
            row.Amount, row.Description, row.Status.ToString(), row.SubmittedAt, row.ExpiresAt,
            row.InspectionIsPaid, row.InspectionFeeSnapshot,
            QuotationSettlement.Map(
                row.Status, row.DecidedAt, row.AgreedAmount, row.InspectionCreditAmount, row.Payment),
            Evaluate(
                row.Status, row.ExpiresAt, row.RequestStatus, row.RequiresInspection, row.InspectionCompleted,
                ApplicableFee(row.RequiresInspection, row.InspectionCompleted, row.InspectionFeeSnapshot),
                row.Payment, row.OtherAccepted, row.Amount, now));

    private static decimal ApplicableFee(bool requiresInspection, bool inspectionCompleted, decimal? feeSnapshot) =>
        requiresInspection && inspectionCompleted ? feeSnapshot ?? 0m : 0m;

    private static CustomerQuotationActions Evaluate(
        QuotationStatus status, DateTimeOffset expiresAt, ServiceRequestStatus requestStatus,
        bool requiresInspection, bool inspectionCompleted, decimal inspectionFee, InspectionPayment? payment,
        bool otherAccepted, decimal amount, DateTimeOffset now)
    {
        var undecided = status == QuotationStatus.Submitted && expiresAt > now;
        var open = undecided && requestStatus == ServiceRequestStatus.Open;
        var blocked = !undecided ? null
            : requestStatus != ServiceRequestStatus.Open ? "The service request is no longer open."
            : otherAccepted ? "You have already accepted another quotation for this request."
            : requiresInspection && !inspectionCompleted ? "No completed inspection is recorded for this quotation."
            : payment?.Status == InspectionPaymentStatus.Due
                ? "Pay the professional the inspection fee and report it before accepting."
            : payment?.Status == InspectionPaymentStatus.AwaitingConfirmation
                ? "Waiting for the professional to confirm the inspection fee."
            : null;
        var canAccept = open && blocked is null;
        return new(
            canAccept,
            open,
            open && !otherAccepted && inspectionFee > 0 && payment is null,
            payment?.Status == InspectionPaymentStatus.Due,
            blocked,
            canAccept ? payment?.CreditFor(amount, now) ?? 0m : 0m);
    }

    private async Task<CustomerQuotationInfo> ChangeAsync(
        string userId,
        Guid quotationId,
        Func<DecisionContext, DateTimeOffset, Task> change,
        CancellationToken ct)
    {
        var requestId = await Owned(userId)
            .Where(item => item.Id == quotationId)
            .Select(item => (Guid?)item.ServiceRequestId)
            .SingleOrDefaultAsync(ct)
            ?? throw QuotationExceptions.NotOwned();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            // The request row lock serializes decisions, so two quotations cannot both be accepted.
            var request = await db.ServiceRequests
                .FromSqlInterpolated($"SELECT * FROM [dbo].[ServiceRequests] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {requestId}")
                .SingleAsync(ct);
            var quotation = await db.Quotations
                .Include(item => item.InspectionPayment)
                .SingleAsync(item => item.Id == quotationId, ct);
            var requiresInspection = request.RequestType == ServiceRequestType.NeedsInspection;
            var inspected = requiresInspection && await db.InspectionRecords.AnyAsync(record =>
                record.InspectionAssignment.ServiceRequestId == requestId
                && record.InspectionAssignment.ProfessionalProfileId == quotation.ProfessionalProfileId, ct);
            var otherAccepted = await db.Quotations.AnyAsync(other =>
                other.ServiceRequestId == requestId && other.Id != quotationId
                && other.Status == QuotationStatus.Accepted, ct);

            await change(
                new DecisionContext(
                    quotation, request.Status, requiresInspection, inspected, otherAccepted),
                timeProvider.GetUtcNow());
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Changed();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqlException { Number: 2601 or 2627 or 1205 })
        {
            throw Changed();
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            throw Changed();
        }

        db.ChangeTracker.Clear();
        return await GetAsync(userId, quotationId, ct);
    }

    private static QuotationException Conflict(string message) => new(message, 409);

    private static QuotationException Changed() =>
        Conflict("The quotation changed while you were acting on it. Refresh and try again.");

    private sealed record DecisionContext(
        Quotation Quotation,
        ServiceRequestStatus RequestStatus,
        bool RequiresInspection,
        bool InspectionCompleted,
        bool OtherAccepted)
    {
        public decimal InspectionFee =>
            ApplicableFee(RequiresInspection, InspectionCompleted, Quotation.InspectionFeeSnapshot);

        public CustomerQuotationActions Actions(DateTimeOffset now) => Evaluate(
            Quotation.Status, Quotation.ExpiresAt, RequestStatus, RequiresInspection, InspectionCompleted,
            InspectionFee, Quotation.InspectionPayment, OtherAccepted, Quotation.OriginalAmount, now);
    }

    private sealed record QuotationRow(
        Guid Id, Guid RequestId, string ServiceName, string RequestDescription, bool RequiresInspection,
        string ProfessionalName, Guid ProfessionalProfileId, int? ProfessionalExperienceYears,
        decimal Amount, string? Description, QuotationStatus Status,
        DateTimeOffset SubmittedAt, DateTimeOffset ExpiresAt, bool? InspectionIsPaid, decimal? InspectionFeeSnapshot,
        ServiceRequestStatus RequestStatus, bool InspectionCompleted, bool OtherAccepted,
        DateTimeOffset? DecidedAt, decimal? AgreedAmount, decimal? InspectionCreditAmount,
        InspectionPayment? Payment);
}
