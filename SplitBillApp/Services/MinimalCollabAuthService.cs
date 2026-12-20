using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SplitBillApp.Services;

public sealed class SavedCredentialEntry
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? CountryCode { get; set; }
    public string? PhoneNumber { get; set; }
}

public sealed record AuthApiResponse(
    string Token,
    string Username,
    string? CountryCode = null,
    string? PhoneNumber = null);

public sealed record UsernameCheckResponse(string Username, bool Available, string? Reason = null);

public sealed record FriendInviteDto(
    string Id,
    string FromUsername,
    string ToUsername,
    string? ToCountryCode,
    string? ToPhoneNumber,
    string Status);

public sealed record InvitesSummaryResponse(List<FriendInviteDto> Incoming, List<string> Friends);

public sealed class MinimalCollabAuthService
{
    private static string BaseUrl => ApiEndpoints.BaseUrl.TrimEnd('/');
    private const string TokenKey = "splitify_collab_jwt";
    private const string ActiveUserKey = "splitify_collab_active_username";
    private const string SavedCredentialsKey = "splitify_collab_saved_credentials_v1";

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(75) };

    public static string NormalizeCode(string? code)
    {
        var c = (code ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(c)) return string.Empty;
        return c.StartsWith("+") ? c : "+" + c;
    }

    public static string NormalizePhone10(string? phone)
    {
        return new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
    }

    public async Task<string?> GetActiveUsernameAsync()
    {
        var token = await SecureStorage.Default.GetAsync(TokenKey);
        if (string.IsNullOrWhiteSpace(token))
            return null;

        return await SecureStorage.Default.GetAsync(ActiveUserKey);
    }

    public async Task<List<SavedCredentialEntry>> GetSavedCredentialsAsync()
    {
        var raw = await SecureStorage.Default.GetAsync(SavedCredentialsKey);
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        try
        {
            return JsonSerializer.Deserialize<List<SavedCredentialEntry>>(raw) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<UsernameCheckResponse> CheckUsernameAsync(string username)
    {
        var clean = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(clean))
            return new UsernameCheckResponse(string.Empty, false, "Enter a username");

        var resp = await _http.GetAsync($"{BaseUrl}/api/auth/check-username?username={Uri.EscapeDataString(clean)}");
        if (!resp.IsSuccessStatusCode)
            return new UsernameCheckResponse(clean, false, "Could not check username");

        var data = await resp.Content.ReadFromJsonAsync<UsernameCheckResponse>();
        return data ?? new UsernameCheckResponse(clean, false, "Invalid response");
    }

    public async Task<(bool Ok, string Message, string? Username)> RegisterAsync(
        string username,
        string password,
        string? countryCode = null,
        string? phoneNumber = null)
    {
        var clean = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(clean) || string.IsNullOrWhiteSpace(password))
            return (false, "Username and password are required.", null);

        var code = NormalizeCode(countryCode);
        var phone10 = NormalizePhone10(phoneNumber);

        if (!string.IsNullOrWhiteSpace(phone10) || !string.IsNullOrWhiteSpace(code))
        {
            if (string.IsNullOrWhiteSpace(code) || phone10.Length != 10)
                return (false, "Select a country code and enter a 10-digit phone number (or leave both blank).", null);
        }

        var payload = new
        {
            Username = clean,
            Password = password,
            CountryCode = string.IsNullOrWhiteSpace(phone10) ? null : code,
            PhoneNumber = string.IsNullOrWhiteSpace(phone10) ? null : phone10
        };

        var resp = await _http.PostAsJsonAsync($"{BaseUrl}/api/auth/register", payload);
        if (!resp.IsSuccessStatusCode)
        {
            var errBody = await resp.Content.ReadAsStringAsync();
            return (false, string.IsNullOrWhiteSpace(errBody) ? "Registration failed." : errBody, null);
        }

        var auth = await resp.Content.ReadFromJsonAsync<AuthApiResponse>();
        if (auth is null || string.IsNullOrWhiteSpace(auth.Token))
            return (false, "Invalid token received.", null);

        await PersistSessionAndCredentialAsync(auth.Token, auth.Username, password, auth.CountryCode, auth.PhoneNumber);
        return (true, $"Registered and logged in as @{auth.Username}", auth.Username);
    }

    public async Task<(bool Ok, string Message, string? Username)> LoginAsync(string username, string password)
    {
        var clean = (username ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(clean) || string.IsNullOrWhiteSpace(password))
            return (false, "Username and password are required.", null);

        var resp = await _http.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new { Username = clean, Password = password });
        if (!resp.IsSuccessStatusCode)
            return (false, "Invalid username or password.", null);

        var auth = await resp.Content.ReadFromJsonAsync<AuthApiResponse>();
        if (auth is null || string.IsNullOrWhiteSpace(auth.Token))
            return (false, "Invalid token received.", null);

        await PersistSessionAndCredentialAsync(auth.Token, auth.Username, password, auth.CountryCode, auth.PhoneNumber);
        return (true, $"Logged in as @{auth.Username}", auth.Username);
    }

    public Task LogoutAsync()
    {
        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(ActiveUserKey);
        return Task.CompletedTask;
    }

    public async Task<(bool Ok, string Message)> InviteFriendByPhoneAsync(string? countryCode, string? phoneNumber, string? fallbackUsername = null)
    {
        var client = await CreateAuthorizedClientAsync();
        if (client is null)
            return (false, "You must be logged in to invite a friend.");

        var code = NormalizeCode(countryCode);
        var phone10 = NormalizePhone10(phoneNumber);
        var cleanUser = (fallbackUsername ?? string.Empty).Trim().TrimStart('@').ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(phone10) || !string.IsNullOrWhiteSpace(code))
        {
            if (string.IsNullOrWhiteSpace(code) || phone10.Length != 10)
                return (false, "Select a country code and enter a 10-digit phone number.");
        }
        else if (string.IsNullOrWhiteSpace(cleanUser))
        {
            return (false, "Enter your friend's country code + 10-digit phone number.");
        }

        var payload = new
        {
            TargetUsername = string.IsNullOrWhiteSpace(phone10) ? cleanUser : null,
            TargetCountryCode = string.IsNullOrWhiteSpace(phone10) ? null : code,
            TargetPhoneNumber = string.IsNullOrWhiteSpace(phone10) ? null : phone10
        };

        var resp = await client.PostAsJsonAsync($"{BaseUrl}/api/friends/invite", payload);
        var body = await resp.Content.ReadAsStringAsync();
        if (!resp.IsSuccessStatusCode)
            return (false, string.IsNullOrWhiteSpace(body) ? "Invite failed." : body);

        var label = !string.IsNullOrWhiteSpace(phone10) ? $"{code} {phone10}" : $"@{cleanUser}";
        return (true, $"Invite sent to {label} (Pending).");
    }

    public async Task<InvitesSummaryResponse> GetInvitesAndFriendsAsync()
    {
        var client = await CreateAuthorizedClientAsync();
        if (client is null)
            return new InvitesSummaryResponse([], []);

        var resp = await client.GetAsync($"{BaseUrl}/api/friends/invites");
        if (!resp.IsSuccessStatusCode)
            return new InvitesSummaryResponse([], []);

        return await resp.Content.ReadFromJsonAsync<InvitesSummaryResponse>() ?? new InvitesSummaryResponse([], []);
    }

    public async Task<bool> RespondToInviteAsync(string inviteId, bool accept)
    {
        var client = await CreateAuthorizedClientAsync();
        if (client is null)
            return false;

        var resp = await client.PostAsJsonAsync($"{BaseUrl}/api/friends/invites/respond", new { InviteId = inviteId, Accept = accept });
        return resp.IsSuccessStatusCode;
    }

    private async Task<HttpClient?> CreateAuthorizedClientAsync()
    {
        var token = await SecureStorage.Default.GetAsync(TokenKey);
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(75) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task PersistSessionAndCredentialAsync(
        string token,
        string username,
        string password,
        string? countryCode,
        string? phoneNumber)
    {
        await SecureStorage.Default.SetAsync(TokenKey, token);
        await SecureStorage.Default.SetAsync(ActiveUserKey, username);

        var list = await GetSavedCredentialsAsync();
        var existing = list.FirstOrDefault(x => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            list.Add(new SavedCredentialEntry
            {
                Username = username,
                Password = password,
                CountryCode = countryCode,
                PhoneNumber = phoneNumber
            });
        }
        else
        {
            existing.Password = password;
            if (!string.IsNullOrWhiteSpace(countryCode)) existing.CountryCode = countryCode;
            if (!string.IsNullOrWhiteSpace(phoneNumber)) existing.PhoneNumber = phoneNumber;
        }

        await SecureStorage.Default.SetAsync(SavedCredentialsKey, JsonSerializer.Serialize(list));
    }
}

