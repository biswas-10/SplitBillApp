namespace SplitBill.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = "SplitBill.Api";
    public string Audience { get; init; } = "SplitBill.Maui";
    public string SigningKey { get; init; } = string.Empty;
    public int ExpiryMinutes { get; init; } = 525600;
}
