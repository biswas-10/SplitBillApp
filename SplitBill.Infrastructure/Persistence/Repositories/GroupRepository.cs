using Microsoft.EntityFrameworkCore;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.DTOs;
using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;

namespace SplitBill.Infrastructure.Persistence.Repositories;

internal sealed class GroupRepository(SplitBillDbContext dbContext) : IGroupRepository
{
    public Task<ExpenseGroup?> GetByIdWithMembersAsync(Guid groupId, CancellationToken ct = default)
        => dbContext.ExpenseGroups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, ct);

    public async Task<IReadOnlyList<ExpenseGroup>> ListForUserWithMembersAsync(Guid userId, CancellationToken ct = default)
        => await dbContext.ExpenseGroups
            .AsNoTracking()
            .Include(g => g.Members)
            .Where(g => g.Members.Any(m => m.UserId == userId && m.InvitationStatus != InvitationStatus.Declined))
            .OrderByDescending(g => g.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PendingInvitationDto>> GetPendingInvitationsForUserAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        return await (
            from m in dbContext.MemberAccounts.AsNoTracking()
            join g in dbContext.ExpenseGroups.AsNoTracking() on m.GroupId equals g.GroupId
            join creator in dbContext.UserAccounts.AsNoTracking() on g.CreatedByUserId equals creator.UserId
            where m.UserId == userId && m.InvitationStatus == InvitationStatus.Pending
            orderby g.CreatedAtUtc descending
            select new PendingInvitationDto(
                g.GroupId,
                g.Name,
                g.Currency,
                m.AccountId,
                creator.Username,
                creator.DisplayName,
                g.CreatedAtUtc)
        ).ToListAsync(ct);
    }

    public Task UpdateMemberUsernameAsync(Guid userId, string newUsername, CancellationToken ct = default)
        => dbContext.MemberAccounts
            .Where(m => m.UserId == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.Username, newUsername), ct);

    public Task AddAsync(ExpenseGroup group, CancellationToken ct = default)
        => dbContext.ExpenseGroups.AddAsync(group, ct).AsTask();
}
