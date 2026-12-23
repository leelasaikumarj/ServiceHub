using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ServiceHub.Application.Accounts;

namespace ServiceHub.API.Authentication;

public sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt, AccountInfo User);

public sealed class TokenSettings(string issuer, string audience, string signingKey, int expiryMinutes)
{
    public string Issuer { get; } = issuer;
    public string Audience { get; } = audience;
    public string SigningKey { get; } = signingKey;
    public int ExpiryMinutes { get; } = expiryMinutes;
}

public sealed class TokenService(TokenSettings settings)
{
    public TokenResponse Create(AccountInfo account)
    {
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(settings.ExpiryMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.UserId),
            new("oid", account.UserId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(account.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expiresAt, account);
    }
}
