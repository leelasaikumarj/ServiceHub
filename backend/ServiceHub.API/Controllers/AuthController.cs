using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;

namespace ServiceHub.API.Controllers;

public sealed class RegisterRequest
{
    [Required, StringLength(200, MinimumLength = 1), RegularExpression(@".*\S.*")]
    public string FullName { get; init; } = "";

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = "";

    [Required, StringLength(32), RegularExpression(@"^\+?(?=(?:[^0-9]*[0-9]){7,15}[^0-9]*$)[0-9 ()-]+$")]
    public string PhoneNumber { get; init; } = "";

    [Required, StringLength(128, MinimumLength = 6)]
    public string Password { get; init; } = "";

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; init; } = "";

    [Required, RegularExpression("^(Customer|Professional)$")]
    public string AccountType { get; init; } = "";
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; init; } = "";

    [Required, StringLength(128)]
    public string Password { get; init; } = "";
}

public sealed class UpdateProfileRequest
{
    [Required, StringLength(200, MinimumLength = 1), RegularExpression(@".*\S.*")]
    public string FullName { get; init; } = "";

    [Required, StringLength(32), RegularExpression(@"^\+?(?=(?:[^0-9]*[0-9]){7,15}[^0-9]*$)[0-9 ()-]+$")]
    public string PhoneNumber { get; init; } = "";
}

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IAccountService accounts, TokenService tokens) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("authentication")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(
            new RegisterAccount(request.FullName, request.Email, request.PhoneNumber, request.Password, request.AccountType),
            cancellationToken);
        return result.Account is null ? BadRequest(new { errors = result.Errors }) : Ok(result.Account);
    }

    [AllowAnonymous]
    [EnableRateLimiting("authentication")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var account = await accounts.AuthenticateAsync(request.Email, request.Password, cancellationToken);
        return account is null
            ? Unauthorized(new { message = "Invalid email or password." })
            : Ok(tokens.Create(account));
    }

    [Authorize(Policy = "Authenticated")]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, cancellationToken);
        return account is null ? Unauthorized() : Ok(account);
    }
}
