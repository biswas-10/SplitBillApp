using SplitBillApp.Models;

namespace SplitBillApp.Services;

public sealed record SavedUserCredentials(string Username, string Password);

public sealed record AuthSessionSnapshot(
    Guid UserId,
    string Username,
    string DisplayName,
    string AccessToken,
    DateTimeOffset? ExpiresAtUtc);

public interface IAuthSessionService
{
    AuthSessionSnapshot? Current { get; }
    string? LastSelectedUsername { get; }

    Task<bool> TryRestoreActiveSessionAsync(CancellationToken ct = default);
    Task<string?> GetValidAccessTokenAsync(CancellationToken ct = default);
    Task<string?> RefreshTokenAsync(CancellationToken ct = default);

    Task SaveRegisteredCredentialsAsync(string username, string password);
    Task<SavedUserCredentials?> GetSavedCredentialsForUserAsync(string? username);
    Task SaveLoginSessionAsync(AuthResponse auth, string rawPassword);
    Task<AuthResponse> ChangeUsernameAsync(string newUsername, CancellationToken ct = default);
    Task LogoutAsync();
}
