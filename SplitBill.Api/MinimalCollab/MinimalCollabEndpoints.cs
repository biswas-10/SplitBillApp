using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace SplitBill.Api.MinimalCollab;

public record RegisterRequest(
    string Username,
    string Password,
    string? CountryCode = null,
    string? PhoneNumber = null);

public record LoginRequest(string Username, string Password);

public record InviteFriendRequest(
    string? TargetUsername = null,
    string? TargetCountryCode = null,
    string? TargetPhoneNumber = null);

public record RespondInviteRequest(string InviteId, bool Accept);

public sealed class UserAccount
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? CountryCode { get; set; }
    public string? PhoneNumber { get; set; }
}

public sealed class FriendInvite
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string FromUsername { get; init; } = string.Empty;
    public string ToUsername { get; init; } = string.Empty;
    public string? ToCountryCode { get; init; }
    public string? ToPhoneNumber { get; init; }
    public string Status { get; set; } = "Pending"; // Pending | Accepted | Declined
}

public sealed class CollabStore
{
    public ConcurrentDictionary<string, UserAccount> UsersByUsername { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<FriendInvite> Invites { get; } = [];
    public object Gate { get; } = new();
}

public static class MinimalCollabEndpoints
{
    private const string DevSigningKey = "Splitify-Minimal-Dev-Signing-Key-Change-In-Prod-123456";

    private static string NormalizeCode(string? code)
    {
        var c = (code ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(c)) return string.Empty;
        return c.StartsWith("+") ? c : "+" + c;
    }

    private static string NormalizePhone10(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        return digits;
    }

    private static string PhoneKey(string countryCode, string phone10) => $"{countryCode}:{phone10}";

    public static WebApplication MapMinimalCollab(this WebApplication app)
    {
        app.MapGet("/api/auth/check-username", (string username, CollabStore store) =>
        {
            var clean = (username ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(clean) || clean.Length < 3)
                return Results.Ok(new { username = clean, available = false, reason = "At least 3 characters required" });

            var exists = store.UsersByUsername.ContainsKey(clean);
            return Results.Ok(new { username = clean, available = !exists });
        });

        app.MapPost("/api/auth/register", (RegisterRequest req, CollabStore store) =>
        {
            var clean = (req.Username ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(clean) || string.IsNullOrWhiteSpace(req.Password))
                return Results.BadRequest(new { error = "Username and password are required." });

            if (store.UsersByUsername.ContainsKey(clean))
                return Results.Conflict(new { error = "Username is already taken." });

            var countryCode = NormalizeCode(req.CountryCode);
            var phone10 = NormalizePhone10(req.PhoneNumber);

            string? storedCountry = null;
            string? storedPhone = null;

            if (!string.IsNullOrWhiteSpace(countryCode) || !string.IsNullOrWhiteSpace(phone10))
            {
                if (string.IsNullOrWhiteSpace(countryCode) || phone10.Length != 10)
                    return Results.BadRequest(new { error = "Phone number must be 10 digits with a country code." });

                var targetKey = PhoneKey(countryCode, phone10);
                var phoneTaken = store.UsersByUsername.Values.Any(u =>
                    !string.IsNullOrWhiteSpace(u.CountryCode) &&
                    !string.IsNullOrWhiteSpace(u.PhoneNumber) &&
                    PhoneKey(u.CountryCode!, u.PhoneNumber!) == targetKey);

                if (phoneTaken)
                    return Results.Conflict(new { error = "That phone number is already registered." });

                storedCountry = countryCode;
                storedPhone = phone10;
            }

            var user = new UserAccount
            {
                Username = clean,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
                CountryCode = storedCountry,
                PhoneNumber = storedPhone
            };

            if (!store.UsersByUsername.TryAdd(clean, user))
                return Results.Conflict(new { error = "Username is already taken." });

            var token = CreateToken(user.Id, user.Username);
            return Results.Ok(new
            {
                token,
                username = user.Username,
                countryCode = user.CountryCode,
                phoneNumber = user.PhoneNumber
            });
        });

        app.MapPost("/api/auth/login", (LoginRequest req, CollabStore store) =>
        {
            var clean = (req.Username ?? string.Empty).Trim().ToLowerInvariant();
            if (!store.UsersByUsername.TryGetValue(clean, out var user) ||
                !BCrypt.Net.BCrypt.Verify(req.Password ?? string.Empty, user.PasswordHash))
            {
                return Results.Unauthorized();
            }

            var token = CreateToken(user.Id, user.Username);
            return Results.Ok(new
            {
                token,
                username = user.Username,
                countryCode = user.CountryCode,
                phoneNumber = user.PhoneNumber
            });
        });

        app.MapPost("/api/friends/invite", [Authorize] (InviteFriendRequest req, ClaimsPrincipal principal, CollabStore store) =>
        {
            var fromUser = principal.FindFirstValue(ClaimTypes.Name)?.ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(fromUser))
                return Results.Unauthorized();

            UserAccount? targetUser = null;
            var code = NormalizeCode(req.TargetCountryCode);
            var phone10 = NormalizePhone10(req.TargetPhoneNumber);

            if (!string.IsNullOrWhiteSpace(phone10) || !string.IsNullOrWhiteSpace(code))
            {
                if (string.IsNullOrWhiteSpace(code) || phone10.Length != 10)
                    return Results.BadRequest(new { error = "Select a country code and enter a 10-digit phone number." });

                var key = PhoneKey(code, phone10);
                targetUser = store.UsersByUsername.Values.FirstOrDefault(u =>
                    !string.IsNullOrWhiteSpace(u.CountryCode) &&
                    !string.IsNullOrWhiteSpace(u.PhoneNumber) &&
                    PhoneKey(u.CountryCode!, u.PhoneNumber!) == key);

                if (targetUser is null)
                    return Results.NotFound(new { error = $"No registered user found with {code} {phone10}." });
            }
            else
            {
                var cleanTarget = (req.TargetUsername ?? string.Empty).Trim().TrimStart('@').ToLowerInvariant();
                if (string.IsNullOrWhiteSpace(cleanTarget))
                    return Results.BadRequest(new { error = "Provide a registered phone number with country code or username." });

                store.UsersByUsername.TryGetValue(cleanTarget, out targetUser);
                if (targetUser is null)
                    return Results.NotFound(new { error = "User not found." });
            }

            if (fromUser.Equals(targetUser.Username, StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { error = "You cannot invite yourself." });

            lock (store.Gate)
            {
                var existing = store.Invites.FirstOrDefault(i =>
                    i.FromUsername.Equals(fromUser, StringComparison.OrdinalIgnoreCase) &&
                    i.ToUsername.Equals(targetUser.Username, StringComparison.OrdinalIgnoreCase) &&
                    i.Status == "Pending");

                if (existing is not null)
                    return Results.Ok(existing);

                var invite = new FriendInvite
                {
                    FromUsername = fromUser,
                    ToUsername = targetUser.Username,
                    ToCountryCode = targetUser.CountryCode,
                    ToPhoneNumber = targetUser.PhoneNumber
                };
                store.Invites.Add(invite);
                return Results.Ok(invite);
            }
        });

        app.MapGet("/api/friends/invites", [Authorize] (ClaimsPrincipal principal, CollabStore store) =>
        {
            var me = principal.FindFirstValue(ClaimTypes.Name)?.ToLowerInvariant() ?? string.Empty;
            lock (store.Gate)
            {
                var incoming = store.Invites.Where(i => i.ToUsername == me && i.Status == "Pending").ToList();
                var friends = store.Invites
                    .Where(i => i.Status == "Accepted" && (i.FromUsername == me || i.ToUsername == me))
                    .Select(i => i.FromUsername == me ? i.ToUsername : i.FromUsername)
                    .Distinct()
                    .ToList();

                return Results.Ok(new { incoming, friends });
            }
        });

        app.MapPost("/api/friends/invites/respond", [Authorize] (RespondInviteRequest req, ClaimsPrincipal principal, CollabStore store) =>
        {
            var me = principal.FindFirstValue(ClaimTypes.Name)?.ToLowerInvariant() ?? string.Empty;
            lock (store.Gate)
            {
                var invite = store.Invites.FirstOrDefault(i => i.Id == req.InviteId && i.ToUsername == me);
                if (invite is null) return Results.NotFound();

                invite.Status = req.Accept ? "Accepted" : "Declined";
                return Results.Ok(invite);
            }
        });

        return app;
    }

    private static string CreateToken(string userId, string username)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(DevSigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, username)
        };

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(365),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
