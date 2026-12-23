using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ServiceHub.Application.Accounts;
using ServiceHub.Infrastructure.Persistence;

namespace ServiceHub.Infrastructure.Identity;

public interface IDevelopmentAdminProvisioner
{
    Task ProvisionAsync(CancellationToken cancellationToken);
}

public sealed class DevelopmentAdminProvisioner(
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    ServiceHubDbContext db,
    IConfiguration configuration,
    ILogger<DevelopmentAdminProvisioner> logger) : IDevelopmentAdminProvisioner
{
    public async Task ProvisionAsync(CancellationToken cancellationToken)
    {
        var email = configuration["Admin:Email"]?.Trim();
        var password = configuration["Admin:Password"];
        var fullName = configuration["Admin:FullName"]?.Trim();
        var phone = configuration["Admin:PhoneNumber"]?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(phone))
        {
            throw new InvalidOperationException(
                "Development Admin:Email, Admin:Password, Admin:FullName and Admin:PhoneNumber must be configured using user secrets or environment variables.");
        }

        if (email.Length > 256 || !new EmailAddressAttribute().IsValid(email) ||
            fullName.Length > 200 || password.Length > 128 ||
            phone.Length > 32 || !Regex.IsMatch(phone, @"^\+?(?=(?:[^0-9]*[0-9]){7,15}[^0-9]*$)[0-9 ()-]+$"))
        {
            throw new InvalidOperationException("The development Admin configuration contains invalid values.");
        }

        var existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            await EnsureExistingAdminAsync(existing);
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        if (!await roles.RoleExistsAsync(AccountRoles.Admin))
        {
            EnsureSucceeded(await roles.CreateAsync(new IdentityRole(AccountRoles.Admin)), "create the Admin role");
        }

        existing = await users.FindByEmailAsync(email);
        if (existing is not null)
        {
            await EnsureExistingAdminAsync(existing);
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            PhoneNumber = phone,
            NormalizedPhoneNumber = new string(phone.Where(char.IsAsciiDigit).ToArray())
        };

        try
        {
            EnsureSucceeded(await users.CreateAsync(user, password), "create the development Admin account");
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new InvalidOperationException("The development Admin email or phone number conflicts with an existing account.");
        }
        EnsureSucceeded(await users.AddToRoleAsync(user, AccountRoles.Admin), "assign the Admin role");
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("The development Admin account was created.");
    }

    private async Task EnsureExistingAdminAsync(ApplicationUser existing)
    {
        if (!await users.IsInRoleAsync(existing, AccountRoles.Admin))
        {
            throw new InvalidOperationException(
                "The configured development Admin email belongs to an existing non-Admin account; it will not be promoted.");
        }

        logger.LogInformation("The development Admin account already exists; no changes were made.");
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not {operation}. Identity error codes: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
        }
    }
}
