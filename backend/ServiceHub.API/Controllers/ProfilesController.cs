using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceHub.API.Authentication;
using ServiceHub.Application.Accounts;

namespace ServiceHub.API.Controllers;

[ApiController]
[Route("api/v1/profiles")]
public sealed class ProfilesController(IAccountService accounts, TokenService tokens) : ControllerBase
{
    [Authorize(Policy = AccountRoles.Customer)]
    [HttpGet("customer")]
    public async Task<IActionResult> Customer(CancellationToken cancellationToken) =>
        await GetProfileAsync(AccountRoles.Customer, cancellationToken);

    [Authorize(Policy = AccountRoles.Professional)]
    [HttpGet("professional")]
    public async Task<IActionResult> Professional(CancellationToken cancellationToken) =>
        await GetProfileAsync(AccountRoles.Professional, cancellationToken);

    [Authorize(Policy = AccountRoles.Customer)]
    [HttpPut("customer")]
    public async Task<IActionResult> UpdateCustomer(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        await UpdateAsync(AccountRoles.Customer, request, cancellationToken);

    [Authorize(Policy = AccountRoles.Professional)]
    [HttpPut("professional")]
    public async Task<IActionResult> UpdateProfessional(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        await UpdateAsync(AccountRoles.Professional, request, cancellationToken);

    [Authorize(Policy = AccountRoles.Customer)]
    [HttpPost("professional")]
    public async Task<IActionResult> CreateProfessional(CancellationToken cancellationToken)
    {
        var result = await accounts.CreateProfessionalProfileAsync(UserId, cancellationToken);
        return result.Account is null ? BadRequest(new { errors = result.Errors }) : Ok(tokens.Create(result.Account));
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<IActionResult> GetProfileAsync(string type, CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(UserId, cancellationToken);
        if (account is null) return Unauthorized();
        if (type == AccountRoles.Customer && account.CustomerProfile is null) return NotFound();
        if (type == AccountRoles.Professional && account.ProfessionalProfile is null) return NotFound();
        return Ok(account);
    }

    private async Task<IActionResult> UpdateAsync(
        string type, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var result = await accounts.UpdateProfileAsync(UserId, type,
            new UpdateAccountProfile(request.FullName, request.PhoneNumber), cancellationToken);
        return result.Account is null ? BadRequest(new { errors = result.Errors }) : Ok(result.Account);
    }
}
