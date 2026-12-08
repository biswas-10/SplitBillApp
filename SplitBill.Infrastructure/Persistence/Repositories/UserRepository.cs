using Microsoft.EntityFrameworkCore;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(SplitBillDbContext dbContext) : IUserRepository
{
    public Task<UserAccount?> GetByIdAsync(Guid userId, CancellationToken ct = default)
        => dbContext.UserAccounts.FirstOrDefaultAsync(u => u.UserId == userId, ct);

    public Task<UserAccount?> GetByUsernameAsync(string normalizedUsername, CancellationToken ct = default)
        => dbContext.UserAccounts.FirstOrDefaultAsync(u => u.Username == normalizedUsername, ct);

    public Task<UserAccount?> GetByPhoneAsync(string phoneCountryCode, string phoneNumber, CancellationToken ct = default)
        => dbContext.UserAccounts.FirstOrDefaultAsync(
            u => u.PhoneCountryCode == phoneCountryCode && u.PhoneNumber == phoneNumber, ct);

    public async Task<IReadOnlyList<UserAccount>> GetByUsernamesAsync(
        IReadOnlyCollection<string> normalizedUsernames,
        CancellationToken ct = default)
    {
        if (normalizedUsernames.Count == 0)
        {
            return [];
        }

        return await dbContext.UserAccounts
            .Where(u => normalizedUsernames.Contains(u.Username))
            .ToListAsync(ct);
    }

    public Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken ct = default)
        => dbContext.UserAccounts.AnyAsync(u => u.Username == normalizedUsername, ct);

    public Task<bool> ExistsByPhoneAsync(string phoneCountryCode, string phoneNumber, CancellationToken ct = default)
        => dbContext.UserAccounts.AnyAsync(
            u => u.PhoneCountryCode == phoneCountryCode && u.PhoneNumber == phoneNumber, ct);

    public Task AddAsync(UserAccount user, CancellationToken ct = default)
        => dbContext.UserAccounts.AddAsync(user, ct).AsTask();
}
