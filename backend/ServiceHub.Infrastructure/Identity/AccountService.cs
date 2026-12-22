using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ServiceHub.Application.Accounts;
using ServiceHub.Domain.Profiles;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Identity;

public sealed class AccountService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn,
    ServiceHubDbContext db) : IAccountService
{
    public async Task<AccountResult> RegisterAsync(RegisterAccount request, CancellationToken cancellationToken)
    {
        if (request.AccountType is not (AccountRoles.Customer or AccountRoles.Professional))
        {
            return AccountResult.Failure("Invalid account type.");
        }

        var normalizedPhone = NormalizePhone(request.PhoneNumber);
        if (await db.Users.AnyAsync(user => user.NormalizedPhoneNumber == normalizedPhone, cancellationToken))
        {
            return AccountResult.Failure("The email or phone number is already registered.");
        }

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            NormalizedPhoneNumber = normalizedPhone
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var created = await users.CreateAsync(user, request.Password);
            if (!created.Succeeded)
            {
                return AccountResult.Failure(created.Errors.Select(error =>
                    error.Code is "DuplicateEmail" or "DuplicateUserName"
                        ? "The email or phone number is already registered."
                        : error.Description).ToArray());
            }

            var roleResult = await users.AddToRoleAsync(user, request.AccountType);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException("Failed to assign the initial account role.");
            }

            var now = DateTimeOffset.UtcNow;
            if (request.AccountType == AccountRoles.Customer)
            {
                db.CustomerProfiles.Add(new CustomerProfile
                {
                    Id = Guid.NewGuid(), UserId = user.Id, CreatedAt = now, UpdatedAt = now
                });
            }
            else
            {
                db.ProfessionalProfiles.Add(new ProfessionalProfile
                {
                    Id = Guid.NewGuid(), UserId = user.Id, CreatedAt = now, UpdatedAt = now
                });
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AccountResult.Success((await GetAsync(user.Id, cancellationToken))!);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return AccountResult.Failure("The email or phone number is already registered.");
        }
    }

    public async Task<AccountInfo?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded)
        {
            return null;
        }

        return await GetAsync(user.Id, cancellationToken);
    }

    public async Task<AccountInfo?> GetAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await users.GetRolesAsync(user);
        var customer = await db.CustomerProfiles.AsNoTracking().SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);
        var professional = await db.ProfessionalProfiles.AsNoTracking().SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken);
        return new AccountInfo(
            user.Id, user.FullName, user.Email!, user.PhoneNumber!, roles.ToArray(),
            customer is null ? null : new ProfileInfo(customer.Id, customer.CreatedAt, customer.UpdatedAt),
            professional is null ? null : new ProfessionalProfileInfo(professional.Id, professional.IsVerified, professional.CreatedAt, professional.UpdatedAt));
    }

    public async Task<AccountResult> CreateProfessionalProfileAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null || !await users.IsInRoleAsync(user, AccountRoles.Customer))
        {
            return AccountResult.Failure("Customer account not found.");
        }

        if (await db.ProfessionalProfiles.AnyAsync(profile => profile.UserId == userId, cancellationToken))
        {
            return AccountResult.Failure("Professional profile already exists.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await users.AddToRoleAsync(user, AccountRoles.Professional);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Failed to assign the professional role.");
            }

            var now = DateTimeOffset.UtcNow;
            db.ProfessionalProfiles.Add(new ProfessionalProfile
            {
                Id = Guid.NewGuid(), UserId = userId, CreatedAt = now, UpdatedAt = now
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AccountResult.Success((await GetAsync(userId, cancellationToken))!);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return AccountResult.Failure("Professional profile already exists.");
        }
    }

    public async Task<AccountResult> UpdateProfileAsync(
        string userId, string profileType, UpdateAccountProfile request, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null)
        {
            return AccountResult.Failure("Account not found.");
        }

        var customer = profileType == AccountRoles.Customer
            ? await db.CustomerProfiles.SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken)
            : null;
        var professional = profileType == AccountRoles.Professional
            ? await db.ProfessionalProfiles.SingleOrDefaultAsync(profile => profile.UserId == userId, cancellationToken)
            : null;
        if (customer is null && professional is null)
        {
            return AccountResult.Failure("Profile not found.");
        }

        var normalizedPhone = NormalizePhone(request.PhoneNumber);
        if (await db.Users.AnyAsync(other => other.Id != userId && other.NormalizedPhoneNumber == normalizedPhone, cancellationToken))
        {
            return AccountResult.Failure("The phone number is already registered.");
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        user.NormalizedPhoneNumber = normalizedPhone;
        var now = DateTimeOffset.UtcNow;
        if (customer is not null) customer.UpdatedAt = now;
        if (professional is not null) professional.UpdatedAt = now;
        try
        {
            var updated = await users.UpdateAsync(user);
            if (!updated.Succeeded)
            {
                return AccountResult.Failure(updated.Errors.Select(error => error.Description).ToArray());
            }

            return AccountResult.Success((await GetAsync(userId, cancellationToken))!);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            return AccountResult.Failure("The phone number is already registered.");
        }
    }

    private static string NormalizePhone(string phone) => new(phone.Where(char.IsAsciiDigit).ToArray());

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
