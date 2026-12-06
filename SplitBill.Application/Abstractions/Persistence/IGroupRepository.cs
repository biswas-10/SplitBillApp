using SplitBill.Domain.Entities;

namespace SplitBill.Application.Abstractions.Persistence;

public interface IGroupRepository
{
    Task<ExpenseGroup?> GetByIdWithMembersAsync(Guid groupId, CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseGroup>> ListWithMembersAsync(CancellationToken ct = default);
    Task AddAsync(ExpenseGroup group, CancellationToken ct = default);
}