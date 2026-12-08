using SplitBillApp.Models;

namespace SplitBillApp.Services;

public interface IAuthApiClient
{
    Task<UsernameCheckDto> CheckUsernameAsync(string username, CancellationToken ct = default);
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> ChangeUsernameAsync(string accessToken, ChangeUsernameRequest request, CancellationToken ct = default);
}
