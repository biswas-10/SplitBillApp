using SplitBill.Domain.Entities;

namespace SplitBill.Application.Abstractions.Auth;

public sealed record GeneratedJwtToken(string AccessToken, DateTimeOffset ExpiresAtUtc);

public interface IJwtTokenGenerator
{
    GeneratedJwtToken GenerateToken(UserAccount user);
}
