using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MfaDigital.Api.Infrastructure.Persistence;
using MfaDigital.Api.Modules.Identity.Contracts;
using MfaDigital.Api.Modules.Identity.Domain;
using MfaDigital.Api.Modules.Identity.Services;

namespace MfaDigital.Api.Modules.Identity;

public static class IdentityEndpoints
{
    private static readonly string[] SupportedRoles = ["Administrator", "OrganizationManager", "MissionOfficer", "ReadOnly"];
    private static readonly TimeSpan MfaChallengeLifetime = TimeSpan.FromMinutes(5);

    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/identity").WithTags("Identity");
        group.MapPost("/bootstrap", BootstrapAsync).AllowAnonymous().RequireRateLimiting("identity-auth");
        group.MapPost("/login", LoginAsync).AllowAnonymous().RequireRateLimiting("identity-auth");
        group.MapPost("/login/2fa", CompleteTwoFactorLoginAsync).AllowAnonymous().RequireRateLimiting("identity-auth");
        group.MapPost("/refresh", RefreshAsync).AllowAnonymous().RequireRateLimiting("identity-auth");
        group.MapPost("/logout", LogoutAsync).RequireAuthorization();
        group.MapPost("/mfa/setup", SetupAuthenticatorAsync).RequireAuthorization();
        group.MapPost("/mfa/enable", EnableAuthenticatorAsync).RequireAuthorization();
        group.MapGet("/sessions", ListSessionsAsync).RequireAuthorization();
        group.MapDelete("/sessions/{familyId:guid}", RevokeSessionAsync).RequireAuthorization();
        group.MapPost("/users", CreateUserAsync).RequireAuthorization(policy => policy.RequireRole("Administrator"));
        group.MapGet("/users", ListUsersAsync).RequireAuthorization(policy => policy.RequireRole("Administrator"));
        group.MapPut("/users/{id:guid}/access", UpdateUserAccessAsync).RequireAuthorization(policy => policy.RequireRole("Administrator"));
        group.MapGet("/me", MeAsync).RequireAuthorization();
        return app;
    }

    private static async Task<IResult> BootstrapAsync(
        BootstrapAdminRequest request, IConfiguration configuration,
        UserManager<ApplicationUser> users, RoleManager<ApplicationRole> roles,
        TokenService tokens, CancellationToken cancellationToken)
    {
        var expected = configuration["Bootstrap:Key"];
        if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(request.BootstrapKey) || !CryptographicEquals(expected, request.BootstrapKey))
            return Results.Unauthorized();
        if (await users.Users.AnyAsync(cancellationToken))
            return Results.Conflict(new { code = "bootstrap_closed", message = "Initial administrator setup has already been completed." });
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 256 || !IsStrongPassword(request.Password))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["A valid email and a password of at least 12 characters with upper, lower, digit, and symbol are required."]
            });

        foreach (var roleName in SupportedRoles)
            if (!await roles.RoleExistsAsync(roleName))
                await roles.CreateAsync(new ApplicationRole(roleName));

        var user = new ApplicationUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), EmailConfirmed = true };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded) return IdentityErrors(created);
        var roleResult = await users.AddToRoleAsync(user, "Administrator");
        if (!roleResult.Succeeded) return IdentityErrors(roleResult);
        var issued = await tokens.IssueAsync(user, ["Administrator"], cancellationToken);
        return Results.Ok(new TokenResponse(issued.Access, issued.AccessExpiry, issued.Refresh, issued.RefreshExpiry));
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, UserManager<ApplicationUser> users, AppDbContext db, TokenService tokens,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsEnabled || await users.IsLockedOutAsync(user))
            return Results.Unauthorized();
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Results.Unauthorized();
        }

        if (user.TwoFactorEnabled)
        {
            var challengeToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');
            db.MfaLoginChallenges.Add(new MfaLoginChallenge
            {
                UserId = user.Id,
                TokenHash = TokenService.Hash(challengeToken),
                ExpiresAtUtc = DateTime.UtcNow.Add(MfaChallengeLifetime)
            });
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new
            {
                twoFactorRequired = true,
                challengeToken,
                expiresAtUtc = DateTime.UtcNow.Add(MfaChallengeLifetime)
            });
        }

        await users.ResetAccessFailedCountAsync(user);
        var roles = await users.GetRolesAsync(user);
        var issued = await tokens.IssueAsync(user, roles, cancellationToken);
        return Results.Ok(new TokenResponse(issued.Access, issued.AccessExpiry, issued.Refresh, issued.RefreshExpiry));
    }

    private static async Task<IResult> CompleteTwoFactorLoginAsync(
        TwoFactorLoginRequest request, AppDbContext db, UserManager<ApplicationUser> users,
        TokenService tokens, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ChallengeToken) || string.IsNullOrWhiteSpace(request.Code))
            return Results.Unauthorized();

        var hash = TokenService.Hash(request.ChallengeToken);
        var challenge = await db.MfaLoginChallenges.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (challenge is null || challenge.UsedAtUtc is not null || challenge.ExpiresAtUtc <= DateTime.UtcNow)
            return Results.Unauthorized();

        var user = await users.FindByIdAsync(challenge.UserId.ToString());
        if (user is null || !user.IsEnabled || !user.TwoFactorEnabled || await users.IsLockedOutAsync(user))
            return Results.Unauthorized();

        var code = request.Code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
        var valid = await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code);
        if (!valid)
            valid = (await users.RedeemTwoFactorRecoveryCodeAsync(user, code)).Succeeded;
        if (!valid)
        {
            await users.AccessFailedAsync(user);
            return Results.Unauthorized();
        }

        var consumedAt = DateTime.UtcNow;
        if (db.Database.IsRelational())
        {
            var consumed = await db.MfaLoginChallenges
                .Where(x => x.Id == challenge.Id && x.UsedAtUtc == null && x.ExpiresAtUtc > consumedAt)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.UsedAtUtc, consumedAt), cancellationToken);
            if (consumed != 1) return Results.Unauthorized();
        }
        else
        {
            challenge.UsedAtUtc = consumedAt;
            await db.SaveChangesAsync(cancellationToken);
        }
        await users.ResetAccessFailedCountAsync(user);
        var roles = await users.GetRolesAsync(user);
        var issued = await tokens.IssueAsync(user, roles, cancellationToken);
        return Results.Ok(new TokenResponse(issued.Access, issued.AccessExpiry, issued.Refresh, issued.RefreshExpiry));
    }

    private static async Task<IResult> SetupAuthenticatorAsync(
        ClaimsPrincipal principal, UserManager<ApplicationUser> users, CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync(principal, users);
        if (user is null) return Results.Unauthorized();
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            var reset = await users.ResetAuthenticatorKeyAsync(user);
            if (!reset.Succeeded) return IdentityErrors(reset);
            key = await users.GetAuthenticatorKeyAsync(user);
        }
        var issuer = "MFA Digital";
        var label = Uri.EscapeDataString($"{issuer}:{user.Email}");
        var uri = $"otpauth://totp/{label}?secret={Uri.EscapeDataString(key!)}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period=30";
        return Results.Ok(new { sharedKey = key, authenticatorUri = uri });
    }

    private static async Task<IResult> EnableAuthenticatorAsync(
        EnableAuthenticatorRequest request, ClaimsPrincipal principal, UserManager<ApplicationUser> users,
        CancellationToken cancellationToken)
    {
        var user = await CurrentUserAsync(principal, users);
        if (user is null) return Results.Unauthorized();
        var code = request.Code.Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);
        if (!await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["code"] = ["رمز المصادقة غير صحيح أو منتهي الصلاحية."] });

        var enabled = await users.SetTwoFactorEnabledAsync(user, true);
        if (!enabled.Succeeded) return IdentityErrors(enabled);
        var recoveryCodes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        return Results.Ok(new { enabled = true, recoveryCodes = recoveryCodes ?? [] });
    }

    private static async Task<IResult> RefreshAsync(
        RefreshRequest request, AppDbContext db, UserManager<ApplicationUser> users,
        TokenService tokens, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return Results.Unauthorized();
        var hash = TokenService.Hash(request.RefreshToken);
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (stored is null) return Results.Unauthorized();

        var now = DateTime.UtcNow;
        if (stored.RevokedAtUtc is not null)
        {
            if (db.Database.IsRelational())
            {
                await db.RefreshTokens.Where(x => x.FamilyId == stored.FamilyId && x.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAtUtc, now), cancellationToken);
            }
            else
            {
                var familyTokens = await db.RefreshTokens
                    .Where(x => x.FamilyId == stored.FamilyId && x.RevokedAtUtc == null)
                    .ToListAsync(cancellationToken);
                foreach (var token in familyTokens) token.RevokedAtUtc = now;
                await db.SaveChangesAsync(cancellationToken);
            }
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return Results.Unauthorized();
        }
        if (stored.ExpiresAtUtc <= now) return Results.Unauthorized();

        var user = await users.FindByIdAsync(stored.UserId.ToString());
        if (user is null || !user.IsEnabled) return Results.Unauthorized();

        if (db.Database.IsRelational())
        {
            var claimed = await db.RefreshTokens
                .Where(x => x.Id == stored.Id && x.RevokedAtUtc == null && x.ExpiresAtUtc > now)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAtUtc, now), cancellationToken);
            if (claimed != 1)
            {
                var current = await db.RefreshTokens.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == stored.Id, cancellationToken);
                if (current?.RevokedAtUtc is not null)
                {
                    await db.RefreshTokens.Where(x => x.FamilyId == stored.FamilyId && x.RevokedAtUtc == null)
                        .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAtUtc, now), cancellationToken);
                }
                if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                return Results.Unauthorized();
            }
            stored.RevokedAtUtc = now;
        }
        else
        {
            stored.RevokedAtUtc = now;
        }

        var roles = await users.GetRolesAsync(user);
        var issued = await tokens.IssueAsync(user, roles, cancellationToken, stored.FamilyId);
        stored.ReplacedByTokenId = await db.RefreshTokens
            .Where(x => x.UserId == user.Id && x.TokenHash == TokenService.Hash(issued.Refresh))
            .Select(x => (Guid?)x.Id).FirstOrDefaultAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new TokenResponse(issued.Access, issued.AccessExpiry, issued.Refresh, issued.RefreshExpiry));
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var sessionId = Guid.TryParse(principal.FindFirstValue("sid"), out var parsed) ? parsed : (Guid?)null;
        var active = await db.RefreshTokens.Where(x => x.UserId == userId && x.RevokedAtUtc == null &&
            (sessionId == null || x.FamilyId == sessionId)).ToListAsync(cancellationToken);
        foreach (var token in active) token.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ListSessionsAsync(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Results.Unauthorized();
        var currentSessionId = Guid.TryParse(principal.FindFirstValue("sid"), out var sid) ? sid : Guid.Empty;
        var now = DateTime.UtcNow;
        var tokenRows = await db.RefreshTokens.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => new
            {
                x.FamilyId,
                x.CreatedAtUtc,
                x.RevokedAtUtc,
                x.ExpiresAtUtc
            })
            .ToListAsync(cancellationToken);

        var sessions = tokenRows
            .GroupBy(x => x.FamilyId)
            .Select(group => new SessionResponse(
                group.Key,
                group.Min(x => x.CreatedAtUtc),
                group.Max(x => x.CreatedAtUtc),
                group.Any(x => x.RevokedAtUtc == null && x.ExpiresAtUtc > now),
                group.Key == currentSessionId))
            .OrderByDescending(x => x.LastActivityAtUtc)
            .ToArray();
        return Results.Ok(sessions);
    }

    private static async Task<IResult> RevokeSessionAsync(
        Guid familyId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Results.Unauthorized();
        var tokens = await db.RefreshTokens.Where(x => x.UserId == userId && x.FamilyId == familyId &&
            x.RevokedAtUtc == null).ToListAsync(cancellationToken);
        if (tokens.Count == 0) return Results.NotFound();
        foreach (var token in tokens) token.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateUserAsync(
        CreateUserRequest request, UserManager<ApplicationUser> users,
        AppDbContext db, ClaimsPrincipal principal, HttpContext http, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || !IsStrongPassword(request.Password) ||
            !SupportedRoles.Contains(request.Role, StringComparer.Ordinal) || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["user"] = ["Email, strong password, and a supported role are required."]
            });
        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(),
            Email = request.Email.Trim(),
            OrganizationUnitId = request.OrganizationUnitId
        };
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Results.Unauthorized();
        if (request.OrganizationUnitId is Guid unitId && !await db.OrganizationUnits.AnyAsync(x => x.Id == unitId && x.Status == MfaDigital.Api.Modules.Organizations.Domain.RecordStatus.Active, cancellationToken))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["organizationUnitId"] = ["Active organization unit was not found."] });
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return IdentityErrors(result);
        var roleResult = await users.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded) { await users.DeleteAsync(user); return IdentityErrors(roleResult); }
        if (request.MissionIds is not null)
        {
            foreach (var missionId in request.MissionIds.Distinct())
            {
                var exists = await db.Missions.AnyAsync(x => x.Id == missionId && x.Status == MfaDigital.Api.Modules.Organizations.Domain.RecordStatus.Active, cancellationToken);
                if (!exists)
                {
                    await users.DeleteAsync(user);
                    return Results.ValidationProblem(new Dictionary<string, string[]> { ["missionIds"] = [$"Mission {missionId} does not exist or is inactive."] });
                }
                db.UserMissionAssignments.Add(new UserMissionAssignment { UserId = user.Id, MissionId = missionId });
            }
            await db.SaveChangesAsync(cancellationToken);
        }
        db.AuditEvents.Add(new MfaDigital.Api.Modules.Operations.Domain.AuditEvent { ActorUserId = actorId, Action = "UserCreated", EntityType = "ApplicationUser", EntityId = user.Id, MissionId = request.MissionIds?.Distinct().Count() == 1 ? request.MissionIds.Distinct().Single() : null, Reason = request.Reason.Trim(), CorrelationId = http.TraceIdentifier });
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/v1/identity/users/{user.Id}",
            new UserResponse(user.Id, user.Email!, user.IsEnabled, [request.Role], user.OrganizationUnitId, request.MissionIds?.Distinct().ToArray() ?? []));
    }

    private static async Task<IResult> ListUsersAsync(
        UserManager<ApplicationUser> users, AppDbContext db, int page = 1, int pageSize = 20, string? search = null,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["pagination"] = ["Page must be positive and pageSize must be between 1 and 100."]
            });

        var query = users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(x => x.Email != null && x.Email.ToLower().Contains(normalizedSearch));
        }
        query = query.OrderBy(x => x.Email);
        var total = await query.CountAsync(cancellationToken);
        var pageUsers = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var ids = pageUsers.Select(x => x.Id).ToArray();
        var assignments = await db.UserMissionAssignments.AsNoTracking()
            .Where(x => ids.Contains(x.UserId)).ToListAsync(cancellationToken);
        var items = new List<UserResponse>();
        foreach (var user in pageUsers)
        {
            var roles = await users.GetRolesAsync(user);
            var missionIds = assignments.Where(x => x.UserId == user.Id).Select(x => x.MissionId).ToArray();
            items.Add(new UserResponse(user.Id, user.Email ?? string.Empty, user.IsEnabled,
                roles.ToArray(), user.OrganizationUnitId, missionIds));
        }
        return Results.Ok(new PagedUsersResponse(items, page, pageSize, total));
    }

    private static async Task<IResult> UpdateUserAccessAsync(
        Guid id, UpdateUserAccessRequest request, UserManager<ApplicationUser> users,
        AppDbContext db, ClaimsPrincipal principal, HttpContext http, CancellationToken cancellationToken)
    {
        if (!SupportedRoles.Contains(request.Role, StringComparer.Ordinal) || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 500)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["A supported role and an audit reason (1-500 characters) are required."] });
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Results.Unauthorized();

        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return Results.NotFound();

        if (request.OrganizationUnitId is Guid unitId &&
            !await db.OrganizationUnits.AnyAsync(x => x.Id == unitId &&
                x.Status == MfaDigital.Api.Modules.Organizations.Domain.RecordStatus.Active, cancellationToken))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["organizationUnitId"] = ["Active organization unit was not found."] });

        var missionIds = request.MissionIds?.Distinct().ToArray() ?? [];
        var activeMissionCount = await db.Missions.CountAsync(x => missionIds.Contains(x.Id) &&
            x.Status == MfaDigital.Api.Modules.Organizations.Domain.RecordStatus.Active, cancellationToken);
        if (activeMissionCount != missionIds.Length)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["missionIds"] = ["One or more missions do not exist or are inactive."] });

        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        if (db.Database.ProviderName?.Contains("Npgsql", StringComparison.Ordinal) == true)
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(72619403821)", cancellationToken);

        var currentRoles = await users.GetRolesAsync(user);
        if (currentRoles.Contains("Administrator", StringComparer.Ordinal) && (!request.IsEnabled || request.Role != "Administrator"))
        {
            var activeAdministratorCount = await (from account in db.Users
                join userRole in db.UserRoles on account.Id equals userRole.UserId
                join role in db.Roles on userRole.RoleId equals role.Id
                where role.Name == "Administrator" && account.IsEnabled
                select account.Id).Distinct().CountAsync(cancellationToken);
            if (activeAdministratorCount <= 1)
                return Results.Conflict(new { code = "last_administrator", message = "لا يمكن تعطيل أو خفض صلاحية آخر مدير نظام نشط." });
        }
        var removeResult = await users.RemoveFromRolesAsync(user, currentRoles);
        if (!removeResult.Succeeded) return IdentityErrors(removeResult);
        var addResult = await users.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded) return IdentityErrors(addResult);

        user.IsEnabled = request.IsEnabled;
        user.OrganizationUnitId = request.OrganizationUnitId;
        var updateResult = await users.UpdateAsync(user);
        if (!updateResult.Succeeded) return IdentityErrors(updateResult);

        var currentAssignments = await db.UserMissionAssignments.Where(x => x.UserId == user.Id).ToListAsync(cancellationToken);
        db.UserMissionAssignments.RemoveRange(currentAssignments);
        foreach (var missionId in missionIds)
            db.UserMissionAssignments.Add(new UserMissionAssignment { UserId = user.Id, MissionId = missionId });

        var activeTokens = await db.RefreshTokens.Where(x => x.UserId == user.Id && x.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens) token.RevokedAtUtc = DateTime.UtcNow;
        db.AuditEvents.Add(new MfaDigital.Api.Modules.Operations.Domain.AuditEvent { ActorUserId = actorId, Action = "UserAccessUpdated", EntityType = "ApplicationUser", EntityId = user.Id, MissionId = missionIds.Length == 1 ? missionIds[0] : null, Reason = request.Reason.Trim(), CorrelationId = http.TraceIdentifier });
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);

        return Results.Ok(new UserResponse(user.Id, user.Email ?? string.Empty, user.IsEnabled,
            [request.Role], user.OrganizationUnitId, missionIds));
    }

    private static async Task<IResult> MeAsync(
        ClaimsPrincipal principal, UserManager<ApplicationUser> users, AppDbContext db,
        CancellationToken cancellationToken)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = id is null ? null : await users.FindByIdAsync(id);
        if (user is null) return Results.NotFound();
        var roles = await users.GetRolesAsync(user);
        var missions = await db.UserMissionAssignments.AsNoTracking().Where(x => x.UserId == user.Id)
            .Select(x => x.MissionId).ToArrayAsync(cancellationToken);
        return Results.Ok(new UserResponse(user.Id, user.Email!, user.IsEnabled, roles.ToArray(), user.OrganizationUnitId, missions));
    }

    private static Task<ApplicationUser?> CurrentUserAsync(ClaimsPrincipal principal, UserManager<ApplicationUser> users)
    {
        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return id is null ? Task.FromResult<ApplicationUser?>(null) : users.FindByIdAsync(id);
    }

    private static IResult IdentityErrors(IdentityResult result) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["identity"] = result.Errors.Select(x => x.Description).ToArray() });

    private static bool IsStrongPassword(string value) =>
        value is { Length: >= 12 and <= 128 } &&
        value.Any(char.IsUpper) && value.Any(char.IsLower) &&
        value.Any(char.IsDigit) && value.Any(c => !char.IsLetterOrDigit(c));

    private static bool CryptographicEquals(string left, string right)
    {
        var a = System.Text.Encoding.UTF8.GetBytes(left);
        var b = System.Text.Encoding.UTF8.GetBytes(right);
        return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
    }
}
