using SplitBill.Application.DTOs;
using SplitBill.Domain.Entities;

namespace SplitBill.Application.Abstractions.Persistence;

public interface IGroupRepository
{
    Task<ExpenseGroup?> GetByIdWithMembersAsync(Guid groupId, CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseGroup>> ListForUserWithMembersAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<PendingInvitationDto>> GetPendingInvitationsForUserAsync(Guid userId, CancellationToken ct = default);
    Task UpdateMemberUsernameAsync(Guid userId, string newUsername, CancellationToken ct = default);
    Task AddAsync(ExpenseGroup group, CancellationToken ct = default);
}
