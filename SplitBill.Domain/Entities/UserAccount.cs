using System.Text.RegularExpressions;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.Entities;

public sealed partial class UserAccount
{
    private static readonly HashSet<string> AllowedCountryCodes = new(StringComparer.Ordinal)
    {
        "+1", "+91", "+977"
    };

    [GeneratedRegex("^[a-z0-9._]{3,24}$", RegexOptions.Compiled)]
    private static partial Regex UsernameRegex();

    [GeneratedRegex("^[0-9]{10}$", RegexOptions.Compiled)]
    private static partial Regex TenDigitPhoneRegex();

    public Guid UserId { get; private set; }
    public string Username { get; private set; }
    public string DisplayName { get; private set; }
    public string PasswordHash { get; private set; }
    public string? PhoneCountryCode { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

#pragma warning disable CS8618
    private UserAccount() { }
#pragma warning restore CS8618

    private UserAccount(
        Guid userId,
        string username,
        string displayName,
        string passwordHash,
        string? phoneCountryCode,
        string? phoneNumber,
        DateTimeOffset createdAtUtc)
    {
        UserId = userId;
        Username = username;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        PhoneCountryCode = phoneCountryCode;
        PhoneNumber = phoneNumber;
        CreatedAtUtc = createdAtUtc;
    }

    public static string NormalizeUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new DomainException(
                DomainErrorCode.InvalidUsername,
                "Username is required (3-24 characters: lowercase letters, digits, '.' or '_').");
        }

        var normalized = username.Trim().TrimStart('@').ToLowerInvariant();
        if (!UsernameRegex().IsMatch(normalized))
        {
            throw new DomainException(
                DomainErrorCode.InvalidUsername,
                $"Username '{username.Trim()}' must be 3-24 characters using only letters, numbers, '.' or '_'.",
                new Dictionary<string, object?> { ["username"] = username.Trim() });
        }

        return normalized;
    }

    public static bool TryNormalizeUsername(string? username, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(username))
        {
            return false;
        }

        var candidate = username.Trim().TrimStart('@').ToLowerInvariant();
        if (!UsernameRegex().IsMatch(candidate))
        {
            return false;
        }

        normalized = candidate;
        return true;
    }

    public static (string? CountryCode, string? PhoneNumber) NormalizeOptionalPhone(
        string? phoneCountryCode,
        string? phoneNumber)
    {
        var hasCode = !string.IsNullOrWhiteSpace(phoneCountryCode);
        var hasNumber = !string.IsNullOrWhiteSpace(phoneNumber);

        if (!hasCode && !hasNumber)
        {
            return (null, null);
        }

        if (!hasCode || !hasNumber)
        {
            throw new DomainException(
                DomainErrorCode.InvalidPhoneNumber,
                "Both country code (+1, +91, +977) and 10-digit phone number are required.");
        }

        var trimmedCode = phoneCountryCode!.Trim();
        if (!AllowedCountryCodes.Contains(trimmedCode))
        {
            throw new DomainException(
                DomainErrorCode.InvalidPhoneNumber,
                $"Country code '{trimmedCode}' is not supported. Allowed codes: +1, +91, +977.");
        }

        var trimmedNumber = phoneNumber!.Trim();
        if (!TenDigitPhoneRegex().IsMatch(trimmedNumber))
        {
            throw new DomainException(
                DomainErrorCode.InvalidPhoneNumber,
                "Phone number must be exactly 10 digits.");
        }

        return (trimmedCode, trimmedNumber);
    }

    public static UserAccount Create(
        string username,
        string displayName,
        string passwordHash,
        TimeProvider? timeProvider = null,
        string? phoneCountryCode = null,
        string? phoneNumber = null)
    {
        var normalizedUsername = NormalizeUsername(username);

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException(
                DomainErrorCode.InvalidDisplayName,
                "Display name cannot be empty.");
        }

        var trimmedDisplayName = displayName.Trim();
        if (trimmedDisplayName.Length > 100)
        {
            throw new DomainException(
                DomainErrorCode.InvalidDisplayName,
                "Display name cannot exceed 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException(
                DomainErrorCode.InvalidPasswordHash,
                "Password hash cannot be empty.");
        }

        var (normalizedCode, normalizedPhone) = NormalizeOptionalPhone(phoneCountryCode, phoneNumber);
        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();

        return new UserAccount(
            Guid.NewGuid(),
            normalizedUsername,
            trimmedDisplayName,
            passwordHash,
            normalizedCode,
            normalizedPhone,
            utcNow);
    }

    public void ChangeUsername(string newUsername)
    {
        Username = NormalizeUsername(newUsername);
    }
}
