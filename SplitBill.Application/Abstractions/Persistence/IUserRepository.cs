using SplitBill.Domain.Entities;

namespace SplitBill.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<UserAccount?> GetByIdAsync(Guid userId, CancellationToken ct = default);
    Task<UserAccount?> GetByUsernameAsync(string normalizedUsername, CancellationToken ct = default);
    Task<UserAccount?> GetByPhoneAsync(string phoneCountryCode, string phoneNumber, CancellationToken ct = default);
    Task<IReadOnlyList<UserAccount>> GetByUsernamesAsync(IReadOnlyCollection<string> normalizedUsernames, CancellationToken ct = default);
    Task<bool> ExistsByUsernameAsync(string normalizedUsername, CancellationToken ct = default);
    Task<bool> ExistsByPhoneAsync(string phoneCountryCode, string phoneNumber, CancellationToken ct = default);
    Task AddAsync(UserAccount user, CancellationToken ct = default);
}
