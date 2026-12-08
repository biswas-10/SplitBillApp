using SplitBill.Domain.Entities;

namespace SplitBill.Application.Abstractions.Auth;

public interface IPasswordHasherService
{
    string HashPassword(UserAccount user, string password);
    bool VerifyPassword(UserAccount user, string hashedPassword, string providedPassword, out bool rehashNeeded);
}
