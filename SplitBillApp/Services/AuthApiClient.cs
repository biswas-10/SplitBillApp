using System.Net.Http.Headers;
using System.Net.Http.Json;
using SplitBillApp.Models;

namespace SplitBillApp.Services;

public sealed class AuthApiClient(HttpClient httpClient) : IAuthApiClient
{
    public async Task<UsernameCheckDto> CheckUsernameAsync(string username, CancellationToken ct = default)
    {
        var encoded = Uri.EscapeDataString(username ?? string.Empty);
        using var response = await httpClient.GetAsync($"api/auth/check-username?username={encoded}", ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<UsernameCheckDto>(response, ct);
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await httpClient.PostAsJsonAsync("api/auth/register", request, ProblemDetailsParser.JsonOptions, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<AuthResponse>(response, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var response = await httpClient.PostAsJsonAsync("api/auth/login", request, ProblemDetailsParser.JsonOptions, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<AuthResponse>(response, ct);
    }

    public async Task<AuthResponse> ChangeUsernameAsync(
        string accessToken,
        ChangeUsernameRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        using var msg = new HttpRequestMessage(HttpMethod.Put, "api/auth/username")
        {
            Content = JsonContent.Create(request, options: ProblemDetailsParser.JsonOptions)
        };
        msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(msg, ct);
        return await ProblemDetailsParser.ReadRequiredJsonAsync<AuthResponse>(response, ct);
    }
}
