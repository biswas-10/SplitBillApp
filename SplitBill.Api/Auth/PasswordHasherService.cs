using Microsoft.AspNetCore.Identity;
using SplitBill.Application.Abstractions.Auth;
using SplitBill.Domain.Entities;

namespace SplitBill.Api.Auth;

internal sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<UserAccount> _hasher = new();

    public string HashPassword(UserAccount user, string password)
        => _hasher.HashPassword(user, password);

    public bool VerifyPassword(UserAccount user, string hashedPassword, string providedPassword, out bool rehashNeeded)
    {
        var result = _hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
        rehashNeeded = result == PasswordVerificationResult.SuccessRehashNeeded;
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
