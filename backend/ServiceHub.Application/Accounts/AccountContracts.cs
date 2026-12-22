namespace ServiceHub.Application.Accounts;

public static class AccountRoles
{
    public const string Customer = "Customer";
    public const string Professional = "Professional";
    public const string Admin = "Admin";
}

public sealed record RegisterAccount(
    string FullName, string Email, string PhoneNumber, string Password, string AccountType);

public sealed record UpdateAccountProfile(string FullName, string PhoneNumber);

public sealed record ProfileInfo(Guid Id, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record ProfessionalProfileInfo(Guid Id, bool IsVerified, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

public sealed record AccountInfo(
    string UserId,
    string FullName,
    string Email,
    string PhoneNumber,
    IReadOnlyList<string> Roles,
    ProfileInfo? CustomerProfile,
    ProfessionalProfileInfo? ProfessionalProfile);

public sealed record AccountResult(AccountInfo? Account, IReadOnlyList<string> Errors)
{
    public static AccountResult Success(AccountInfo account) => new(account, []);
    public static AccountResult Failure(params string[] errors) => new(null, errors);
}

public interface IAccountService
{
    Task<AccountResult> RegisterAsync(RegisterAccount request, CancellationToken cancellationToken);
    Task<AccountInfo?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken);
    Task<AccountInfo?> GetAsync(string userId, CancellationToken cancellationToken);
    Task<AccountResult> CreateProfessionalProfileAsync(string userId, CancellationToken cancellationToken);
    Task<AccountResult> UpdateProfileAsync(string userId, string profileType, UpdateAccountProfile request, CancellationToken cancellationToken);
}
