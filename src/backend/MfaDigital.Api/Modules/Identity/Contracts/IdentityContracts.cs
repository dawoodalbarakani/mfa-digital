namespace MfaDigital.Api.Modules.Identity.Contracts;

public sealed record BootstrapAdminRequest(string BootstrapKey, string Email, string Password);
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
public sealed record TwoFactorLoginRequest(string ChallengeToken, string Code);
public sealed record EnableAuthenticatorRequest(string Code);
public sealed record CreateUserRequest(string Email, string Password, string Role, Guid? OrganizationUnitId, IReadOnlyCollection<Guid>? MissionIds, string Reason);
public sealed record UpdateUserAccessRequest(bool IsEnabled, string Role, Guid? OrganizationUnitId, IReadOnlyCollection<Guid>? MissionIds, string Reason);
public sealed record PagedUsersResponse(IReadOnlyCollection<UserResponse> Items, int Page, int PageSize, int TotalCount);
public sealed record UserResponse(Guid Id, string Email, bool IsEnabled, string[] Roles, Guid? OrganizationUnitId, Guid[] MissionIds);
public sealed record SessionResponse(Guid Id, DateTime CreatedAtUtc, DateTime LastActivityAtUtc, bool IsActive, bool IsCurrent);
public sealed record TokenResponse(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken, DateTime RefreshTokenExpiresAtUtc);
