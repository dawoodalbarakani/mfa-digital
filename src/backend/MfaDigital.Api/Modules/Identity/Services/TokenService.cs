using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Identity.Domain;

namespace MfaDigital.Api.Modules.Identity.Services;

public sealed class TokenService(IConfiguration configuration, AppDbContext db)
{
    private readonly string _signingKey = configuration["Authentication:SigningKey"]
        ?? throw new InvalidOperationException("Authentication:SigningKey must be configured.");
    private readonly string _issuer = configuration["Authentication:Issuer"] ?? "MfaDigital";
    private readonly string _audience = configuration["Authentication:Audience"] ?? "MfaDigital.Client";
    private static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(14);

    public async Task<(string Access, DateTime AccessExpiry, string Refresh, DateTime RefreshExpiry)> IssueAsync(
        ApplicationUser user, IList<string> roles, CancellationToken cancellationToken, Guid? familyId = null)
    {
        var now = DateTime.UtcNow;
        var accessExpiry = now.Add(AccessLifetime);
        var sessionId = familyId ?? Guid.NewGuid();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("sid", sessionId.ToString())
        };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        var missionIds = await db.UserMissionAssignments.AsNoTracking()
            .Where(x => x.UserId == user.Id).Select(x => x.MissionId).ToListAsync(cancellationToken);
        claims.AddRange(missionIds.Select(id => new Claim("mission_id", id.ToString())));
        if (user.OrganizationUnitId is Guid unitId)
            claims.Add(new Claim("organization_unit_id", unitId.ToString()));

        var jwt = new JwtSecurityToken(_issuer, _audience, claims, now, accessExpiry, credentials);
        var access = new JwtSecurityTokenHandler().WriteToken(jwt);
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var refreshExpiry = now.Add(RefreshLifetime);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            FamilyId = sessionId,
            TokenHash = Hash(refresh),
            ExpiresAtUtc = refreshExpiry
        });
        await db.SaveChangesAsync(cancellationToken);
        return (access, accessExpiry, refresh, refreshExpiry);
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static TokenValidationParameters ValidationParameters(IConfiguration configuration)
    {
        var key = configuration["Authentication:SigningKey"]
            ?? throw new InvalidOperationException("Authentication:SigningKey must be configured.");
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuration["Authentication:Issuer"] ?? "MfaDigital",
            ValidateAudience = true,
            ValidAudience = configuration["Authentication:Audience"] ?? "MfaDigital.Client",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }
}
