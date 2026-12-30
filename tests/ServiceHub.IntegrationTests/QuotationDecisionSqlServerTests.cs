using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using ServiceHub.Application.Catalogue;
using ServiceHub.Application.Quotations;
using ServiceHub.Application.ServiceRequests;
using ServiceHub.Domain.Quotations;
using ServiceHub.Domain.ServiceRequests;
using DomainQuotation = ServiceHub.Domain.Quotations.Quotation;
using DomainServiceRequest = ServiceHub.Domain.ServiceRequests.ServiceRequest;

namespace ServiceHub.IntegrationTests;

public sealed partial class ServiceRequestSqlServerTests
{
    [Fact]
    public async Task ProfessionalSummaryHandlesEmptyQuotationsAndQuotationsWithoutInspectionPayments()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        var other = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            Assert.Equal(new ProfessionalQuotationSummary(0, 0, 0, 0, 0),
                await ReadProfessionalSummaryAsync(professional));

            var request = await (await CreateRequestAsync(customer, customer.ServiceId))
                .Content.ReadFromJsonAsync<ServiceRequestInfo>();
            var quotation = await SubmitQuotationAsync(professional, request!.Id, 1000m);
            Assert.Null(quotation.Settlement.InspectionPayment);
            Assert.Equal(new ProfessionalQuotationSummary(1, 1, 1, 0, 0),
                await ReadProfessionalSummaryAsync(professional));
            Assert.Equal(new ProfessionalQuotationSummary(1, 0, 0, 0, 0),
                await ReadProfessionalSummaryAsync(other));

            await application.SetQuotationStatusAsync(quotation.Id, QuotationStatus.Expired);
            Assert.Equal(new ProfessionalQuotationSummary(1, 1, 0, 1, 0),
                await ReadProfessionalSummaryAsync(professional));
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteProfessionalAsync(other);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
    public async Task OnlyOneQuotationPerRequestCanBeAcceptedAndOnlyByTheOwner()
    {
        var customer = await application.CreateCustomerAsync();
        var otherCustomer = await application.CreateCustomerAsync();
        var professionalA = await application.CreateProfessionalAsync(customer.ServiceId);
        var professionalB = await application.CreateProfessionalAsync(customer.ServiceId);
        var professionalC = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            var request = await (await CreateRequestAsync(customer, customer.ServiceId))
                .Content.ReadFromJsonAsync<ServiceRequestInfo>();
            var quoteA = await SubmitQuotationAsync(professionalA, request!.Id, 1000m);
            var quoteB = await SubmitQuotationAsync(professionalB, request.Id, 900m);
            var quoteC = await SubmitQuotationAsync(professionalC, request.Id, 800m);

            foreach (var action in new[] { "accept", "reject", "decide-later", "inspection-payment/mark-paid" })
                Assert.Equal(HttpStatusCode.NotFound, await DecideAsync(otherCustomer, quoteA.Id, action));
            using var asProfessional = AuthorizedProfessionalRequest(
                HttpMethod.Post, $"/api/v1/customer/quotations/{quoteA.Id}/accept", professionalA);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(asProfessional)).StatusCode);
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, quoteA.Id, "decide-later"));

            var competing = await Task.WhenAll(
                DecideAsync(customer, quoteA.Id, "accept"), DecideAsync(customer, quoteB.Id, "accept"));
            Assert.Single(competing, status => status == HttpStatusCode.OK);
            Assert.Single(competing, status => status == HttpStatusCode.Conflict);
            var winner = competing[0] == HttpStatusCode.OK ? quoteA : quoteB;
            var loser = winner == quoteA ? quoteB : quoteA;

            var accepted = await ReadCustomerQuotationAsync(customer, winner.Id);
            Assert.Equal("Accepted", accepted.Status);
            Assert.Equal(winner.OriginalAmount, accepted.Settlement.AgreedAmount);
            Assert.Equal(0m, accepted.Settlement.InspectionCreditAmount);
            Assert.Equal(winner.OriginalAmount, accepted.Settlement.PayableAmount);
            Assert.NotNull(accepted.Settlement.DecidedAt);
            Assert.Equal(customer.UserId, (await application.ReadQuotationAsync(winner.Id))!.DecidedByUserId);
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, winner.Id, "accept"));
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, winner.Id, "reject"));

            var waiting = await ReadCustomerQuotationAsync(customer, loser.Id);
            Assert.Equal("Submitted", waiting.Status);
            Assert.False(waiting.Actions.CanAccept);
            Assert.NotNull(waiting.Actions.AcceptBlockedReason);
            Assert.Equal(HttpStatusCode.OK, await DecideAsync(customer, quoteC.Id, "reject"));
            var rejected = await ReadCustomerQuotationAsync(customer, quoteC.Id);
            Assert.Equal("Rejected", rejected.Status);
            Assert.Null(rejected.Settlement.InspectionPayment);

            var processor = application.Services.GetRequiredService<IServiceRequestExpiryProcessor>();
            await processor.CloseExpiredAsync(DateTimeOffset.UtcNow.AddDays(30), CancellationToken.None);
            Assert.Equal(ServiceRequestStatus.Open, (await application.ReadRequestAsync(request.Id))!.Status);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professionalA);
            await application.DeleteProfessionalAsync(professionalB);
            await application.DeleteProfessionalAsync(professionalC);
            await application.DeleteCustomerAsync(customer);
            await application.DeleteCustomerAsync(otherCustomer);
        }
    }

    [Fact]
    public async Task ExpiredQuotationCannotBeAcceptedOrRejected()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            var now = DateTimeOffset.UtcNow;
            var request = DomainServiceRequest.Create(
                Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Synthetic expired quotation",
                ServiceRequestType.KnownProblem, false, "Synthetic address", "Synthetic city",
                null, null, null, 17.4m, 78.4m, now.AddDays(-1));
            await application.InsertRequestAsync(request);
            var quotation = DomainQuotation.Create(
                Guid.NewGuid(), request.Id, professional.ProfileId, 500m, null,
                now.AddMinutes(-1), now.AddDays(-1));
            await application.InsertQuotationAsync(quotation);

            var view = await ReadCustomerQuotationAsync(customer, quotation.Id);
            Assert.False(view.Actions.CanAccept);
            Assert.False(view.Actions.CanReject);
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, quotation.Id, "accept"));
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, quotation.Id, "reject"));
            Assert.Equal(QuotationStatus.Submitted, (await application.ReadQuotationAsync(quotation.Id))!.Status);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
    public async Task DecideLaterBlocksAcceptanceUntilTheProfessionalConfirmsTheFeeThenCreditsHalf()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        var other = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            var requestId = await InsertInspectionRequestAsync(customer);
            await SetInspectionFeeAsync(professional, 250.50m);
            await AcceptAndCompleteInspectionAsync(professional, requestId);
            var quotation = await SubmitQuotationAsync(professional, requestId, 1000m, inspectionIsPaid: true);

            Assert.Equal(HttpStatusCode.Conflict,
                await DecideAsync(customer, quotation.Id, "inspection-payment/mark-paid"));
            Assert.Equal(HttpStatusCode.OK, await DecideAsync(customer, quotation.Id, "decide-later"));
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, quotation.Id, "decide-later"));
            var deferred = await ReadCustomerQuotationAsync(customer, quotation.Id);
            Assert.Equal("Submitted", deferred.Status);
            Assert.Equal(250.50m, deferred.Settlement.InspectionPayment!.Amount);
            Assert.Equal("Due", deferred.Settlement.InspectionPayment.Status);
            Assert.Equal("DecideLater", deferred.Settlement.InspectionPayment.Reason);
            Assert.False(deferred.Actions.CanAccept);
            Assert.Equal(0, (await ReadProfessionalSummaryAsync(professional)).PaymentsAwaitingConfirmation);
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, quotation.Id, "accept"));
            Assert.Equal(HttpStatusCode.Conflict, await ConfirmPaymentAsync(professional, quotation.Id));

            Assert.Equal(HttpStatusCode.OK,
                await DecideAsync(customer, quotation.Id, "inspection-payment/mark-paid"));
            Assert.Equal(HttpStatusCode.Conflict,
                await DecideAsync(customer, quotation.Id, "inspection-payment/mark-paid"));
            Assert.Equal(HttpStatusCode.Conflict, await DecideAsync(customer, quotation.Id, "accept"));
            Assert.Equal(HttpStatusCode.NotFound, await ConfirmPaymentAsync(other, quotation.Id));
            Assert.Equal(1, (await ReadProfessionalSummaryAsync(professional)).PaymentsAwaitingConfirmation);
            Assert.Equal(0, (await ReadProfessionalSummaryAsync(other)).PaymentsAwaitingConfirmation);

            Assert.Equal(HttpStatusCode.OK, await ConfirmPaymentAsync(professional, quotation.Id));
            Assert.Equal(HttpStatusCode.Conflict, await ConfirmPaymentAsync(professional, quotation.Id));
            Assert.Equal(0, (await ReadProfessionalSummaryAsync(professional)).PaymentsAwaitingConfirmation);
            var paid = await ReadCustomerQuotationAsync(customer, quotation.Id);
            Assert.Equal("Paid", paid.Settlement.InspectionPayment!.Status);
            Assert.True(paid.Actions.CanAccept);
            Assert.Equal(125.25m, paid.Actions.CreditIfAcceptedNow);

            Assert.Equal(HttpStatusCode.OK, await DecideAsync(customer, quotation.Id, "accept"));
            var accepted = await ReadCustomerQuotationAsync(customer, quotation.Id);
            Assert.Equal(1000m, accepted.OriginalAmount);
            Assert.Equal(1000m, accepted.Settlement.AgreedAmount);
            Assert.Equal(125.25m, accepted.Settlement.InspectionCreditAmount);
            Assert.Equal(874.75m, accepted.Settlement.PayableAmount);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteProfessionalAsync(other);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Fact]
    public async Task RejectingAnInspectedQuotationKeepsTheFeeDueAndReleasesTheRequest()
    {
        var customer = await application.CreateCustomerAsync();
        var professional = await application.CreateProfessionalAsync(customer.ServiceId);
        var other = await application.CreateProfessionalAsync(customer.ServiceId);
        try
        {
            var requestId = await InsertInspectionRequestAsync(customer);
            await SetInspectionFeeAsync(professional, 200m);
            await AcceptAndCompleteInspectionAsync(professional, requestId);
            var quotation = await SubmitQuotationAsync(professional, requestId, 1000m, inspectionIsPaid: true);

            Assert.Equal(HttpStatusCode.OK, await DecideAsync(customer, quotation.Id, "reject"));
            var rejected = await ReadCustomerQuotationAsync(customer, quotation.Id);
            Assert.Equal("Rejected", rejected.Status);
            Assert.Equal("Rejected", rejected.Settlement.InspectionPayment!.Reason);
            Assert.Equal("Due", rejected.Settlement.InspectionPayment.Status);
            Assert.True(rejected.Actions.CanMarkInspectionPaid);
            Assert.Equal(ServiceRequestStatus.Open, (await application.ReadRequestAsync(requestId))!.Status);
            Assert.Equal(InspectionAssignmentStatus.Released,
                Assert.Single(await application.ReadInspectionAssignmentsAsync(requestId)).Status);

            await AcceptAndCompleteInspectionAsync(other, requestId);
            var replacement = await SubmitQuotationAsync(other, requestId, 900m);
            Assert.Equal(HttpStatusCode.OK,
                await DecideAsync(customer, quotation.Id, "inspection-payment/mark-paid"));
            Assert.Equal(HttpStatusCode.OK, await ConfirmPaymentAsync(professional, quotation.Id));
            Assert.Equal(HttpStatusCode.OK, await DecideAsync(customer, replacement.Id, "accept"));
            var accepted = await ReadCustomerQuotationAsync(customer, replacement.Id);
            Assert.Equal(0m, accepted.Settlement.InspectionCreditAmount);
            Assert.Equal(900m, accepted.Settlement.PayableAmount);
        }
        finally
        {
            await application.DeleteProfessionalAsync(professional);
            await application.DeleteProfessionalAsync(other);
            await application.DeleteCustomerAsync(customer);
        }
    }

    [Theory]
    [InlineData(250.50, 1000, 7, 125.25)]
    [InlineData(250.50, 1000, 8, 0)]
    [InlineData(100.01, 1000, 0, 50.01)]
    [InlineData(500, 100, 0, 100)]
    public void InspectionCreditIsHalfTheConfirmedFeeForSevenDaysAndNeverExceedsTheQuote(
        double fee, double quote, int daysAfterConfirmation, double expected)
    {
        var confirmedAt = DateTimeOffset.UtcNow;
        var payment = InspectionPayment.Create(
            Guid.NewGuid(), Guid.NewGuid(), (decimal)fee, InspectionPaymentReason.DecideLater, confirmedAt);
        Assert.Equal(0m, payment.CreditFor((decimal)quote, confirmedAt));
        Assert.True(payment.TryMarkPaidByCustomer("customer", confirmedAt));
        Assert.True(payment.TryConfirmReceipt("professional", confirmedAt));

        Assert.Equal((decimal)expected,
            payment.CreditFor((decimal)quote, confirmedAt.AddDays(daysAfterConfirmation)));
    }

    private async Task<ProfessionalQuotationSummary> ReadProfessionalSummaryAsync(
        TestApplication.TestProfessional professional)
    {
        using var request = AuthorizedProfessionalRequest(
            HttpMethod.Get, "/api/v1/professional/quotations/summary", professional);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProfessionalQuotationSummary>())!;
    }

    private async Task<Guid> InsertInspectionRequestAsync(TestApplication.TestCustomer customer)
    {
        var request = DomainServiceRequest.Create(
            Guid.NewGuid(), customer.ProfileId, customer.ServiceId, "Synthetic inspection decision",
            ServiceRequestType.NeedsInspection, true, "Synthetic address", "Synthetic city",
            null, null, null, 17.4m, 78.4m, DateTimeOffset.UtcNow);
        await application.InsertRequestAsync(request);
        return request.Id;
    }

    private async Task SetInspectionFeeAsync(TestApplication.TestProfessional professional, decimal fee)
    {
        using var list = AuthorizedProfessionalRequest(HttpMethod.Get, "/api/v1/professional/services", professional);
        var page = await (await client.SendAsync(list)).Content.ReadFromJsonAsync<Page<ProfessionalServiceInfo>>();
        using var update = AuthorizedProfessionalJsonRequest(
            HttpMethod.Put, $"/api/v1/professional/services/{Assert.Single(page!.Items).Id}/inspection-fee",
            professional, new { inspectionFee = fee });
        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(update)).StatusCode);
    }

    private async Task<QuotationInfo> SubmitQuotationAsync(
        TestApplication.TestProfessional professional, Guid requestId, decimal amount, bool? inspectionIsPaid = null)
    {
        var inspected = (await application.ReadRequestAsync(requestId))!.RequestType
            == ServiceRequestType.NeedsInspection;
        using var submit = AuthorizedProfessionalJsonRequest(
            HttpMethod.Post, "/api/v1/professional/quotations", professional,
            new { serviceRequestId = requestId, amount, inspectionIsPaid = inspectionIsPaid ?? (inspected ? false : null) });
        var response = await client.SendAsync(submit);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<QuotationInfo>())!;
    }

    private async Task<HttpStatusCode> DecideAsync(
        TestApplication.TestCustomer customer, Guid quotationId, string action)
    {
        using var request = AuthorizedRequest(
            HttpMethod.Post, $"/api/v1/customer/quotations/{quotationId}/{action}", customer);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private async Task<HttpStatusCode> ConfirmPaymentAsync(
        TestApplication.TestProfessional professional, Guid quotationId)
    {
        using var request = AuthorizedProfessionalRequest(
            HttpMethod.Post,
            $"/api/v1/professional/quotations/{quotationId}/inspection-payment/confirm", professional);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private async Task<CustomerQuotationInfo> ReadCustomerQuotationAsync(
        TestApplication.TestCustomer customer, Guid quotationId)
    {
        using var request = AuthorizedRequest(HttpMethod.Get, $"/api/v1/customer/quotations/{quotationId}", customer);
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CustomerQuotationInfo>())!;
    }
}
