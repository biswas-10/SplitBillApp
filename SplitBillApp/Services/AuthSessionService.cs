using System.Globalization;
using System.Text.Json;
using SplitBillApp.Models;

namespace SplitBillApp.Services;

// LEARN: Stores active JWT + active username for indefinite login until explicit Log Out,
// AND stores per-user saved credentials keyed by normalized username ('splitify_cred_<username>')
// so User A only sees User A's saved credentials and User B only sees User B's.
public sealed class AuthSessionService(IAuthApiClient authApiClient) : IAuthSessionService
{
private const string KeyActiveUserId = "splitify_active_user_id";
private const string KeyActiveUsername = "splitify_active_username";
private const string KeyActiveDisplayName = "splitify_active_display_name";
private const string KeyActiveToken = "splitify_active_jwt";
private const string KeyActiveExpires = "splitify_active_expires_utc";
private const string KeyLastSelectedUser = "splitify_last_selected_username";
private const string CredKeyPrefix = "splitify_cred_";

private readonly SemaphoreSlim _refreshLock = new(1, 1);

public AuthSessionSnapshot? Current { get; private set; }
public string? LastSelectedUsername { get; private set; }

public async Task<bool> TryRestoreActiveSessionAsync(CancellationToken ct = default)
{
    LastSelectedUsername = await SafeGetAsync(KeyLastSelectedUser);

    var userIdRaw = await SafeGetAsync(KeyActiveUserId);
    var username = await SafeGetAsync(KeyActiveUsername);
    var displayName = await SafeGetAsync(KeyActiveDisplayName);
    var token = await SafeGetAsync(KeyActiveToken);
    var expiresRaw = await SafeGetAsync(KeyActiveExpires);

    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(token))
    {
        Current = null;
        return false;
    }

    _ = Guid.TryParse(userIdRaw, out var userId);
    DateTimeOffset? expiresAt = DateTimeOffset.TryParse(
        expiresRaw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedExp)
        ? parsedExp
        : null;

    Current = new AuthSessionSnapshot(userId, username, displayName ?? username, token, expiresAt);

    if (!expiresAt.HasValue || expiresAt.Value > DateTimeOffset.UtcNow.AddMinutes(5))
    {
        return true;
    }

    // Token expired after months away -> silently refresh if we have this user's saved password
    var refreshed = await RefreshTokenAsync(ct);
    return !string.IsNullOrWhiteSpace(refreshed);
}

public async Task<string?> GetValidAccessTokenAsync(CancellationToken ct = default)
{
    if (Current is null)
    {
        await TryRestoreActiveSessionAsync(ct);
    }

    if (Current is null)
    {
        return null;
    }

    if (!Current.ExpiresAtUtc.HasValue || Current.ExpiresAtUtc.Value > DateTimeOffset.UtcNow.AddMinutes(1))
    {
        return Current.AccessToken;
    }

    return await RefreshTokenAsync(ct);
}

public async Task<string?> RefreshTokenAsync(CancellationToken ct = default)
{
    await _refreshLock.WaitAsync(ct);
    try
    {
        if (Current is null)
        {
            return null;
        }

        var creds = await GetSavedCredentialsForUserAsync(Current.Username);
        if (creds is null)
        {
            return null;
        }

        var auth = await authApiClient.LoginAsync(new LoginRequest(creds.Username, creds.Password), ct);
        await SaveLoginSessionAsync(auth, creds.Password);
        return auth.AccessToken;
    }
    catch
    {
        return Current?.AccessToken;
    }
    finally
    {
        _refreshLock.Release();
    }
}

public async Task SaveRegisteredCredentialsAsync(string username, string password)
{
    var normalized = NormalizeUserKey(username);
    if (string.IsNullOrWhiteSpace(normalized) || string.IsNullOrEmpty(password))
    {
        return;
    }

    var payload = JsonSerializer.Serialize(new SavedUserCredentials(normalized, password));
    await SafeSetAsync($"{CredKeyPrefix}{normalized}", payload);
    await SafeSetAsync(KeyLastSelectedUser, normalized);
    LastSelectedUsername = normalized;
}

public async Task<SavedUserCredentials?> GetSavedCredentialsForUserAsync(string? username)
{
    var normalized = NormalizeUserKey(username);
    if (string.IsNullOrWhiteSpace(normalized))
    {
        return null;
    }

    var raw = await SafeGetAsync($"{CredKeyPrefix}{normalized}");
    if (string.IsNullOrWhiteSpace(raw))
    {
        return null;
    }

    try
    {
        return JsonSerializer.Deserialize<SavedUserCredentials>(raw);
    }
    catch
    {
        return null;
    }
}

public async Task SaveLoginSessionAsync(AuthResponse auth, string rawPassword)
{
    ArgumentNullException.ThrowIfNull(auth);

    await SaveRegisteredCredentialsAsync(auth.Username, rawPassword);

    await SafeSetAsync(KeyActiveUserId, auth.UserId.ToString());
    await SafeSetAsync(KeyActiveUsername, auth.Username);
    await SafeSetAsync(KeyActiveDisplayName, auth.DisplayName);
    await SafeSetAsync(KeyActiveToken, auth.AccessToken);
    await SafeSetAsync(KeyActiveExpires, auth.ExpiresAtUtc.ToString("O", CultureInfo.InvariantCulture));
    await SafeSetAsync(KeyLastSelectedUser, auth.Username);

    LastSelectedUsername = auth.Username;
    Current = new AuthSessionSnapshot(
        auth.UserId,
        auth.Username,
        auth.DisplayName,
        auth.AccessToken,
        auth.ExpiresAtUtc);
}

public async Task<AuthResponse> ChangeUsernameAsync(string newUsername, CancellationToken ct = default)
{
    var token = await GetValidAccessTokenAsync(ct)
        ?? throw new InvalidOperationException("Not authenticated.");

    var oldUsername = Current?.Username;
    var oldCreds = await GetSavedCredentialsForUserAsync(oldUsername);

    var updated = await authApiClient.ChangeUsernameAsync(token, new ChangeUsernameRequest(newUsername), ct);
    if (oldCreds is not null)
    {
        SafeRemove($"{CredKeyPrefix}{NormalizeUserKey(oldUsername)}");
    }

    await SaveLoginSessionAsync(updated, oldCreds?.Password ?? string.Empty);
    return updated;
}

public Task LogoutAsync()
{
    if (Current is not null)
    {
        LastSelectedUsername = Current.Username;
    }

    SafeRemove(KeyActiveUserId);
    SafeRemove(KeyActiveUsername);
    SafeRemove(KeyActiveDisplayName);
    SafeRemove(KeyActiveToken);
    SafeRemove(KeyActiveExpires);

    Current = null;
    return Task.CompletedTask;
}

private static string NormalizeUserKey(string? username)
    => string.IsNullOrWhiteSpace(username) ? string.Empty : username.Trim().TrimStart('@').ToLowerInvariant();

private static async Task<string?> SafeGetAsync(string key)
{
    try { return await SecureStorage.Default.GetAsync(key); }
    catch { return Preferences.Default.Get<string?>(key, null); }
}

private static async Task SafeSetAsync(string key, string value)
{
    try { await SecureStorage.Default.SetAsync(key, value); }
    catch { Preferences.Default.Set(key, value); }
}

private static void SafeRemove(string key)
{
    try { SecureStorage.Default.Remove(key); } catch { }
    Preferences.Default.Remove(key);
}
}
