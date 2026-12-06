using Microsoft.EntityFrameworkCore;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Repositories;

internal sealed class GroupRepository(SplitBillDbContext dbContext) : IGroupRepository
{
    public Task<ExpenseGroup?> GetByIdWithMembersAsync(Guid groupId, CancellationToken ct = default)
        => dbContext.ExpenseGroups
            .Include(g => g.Members)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, ct);

    public async Task<IReadOnlyList<ExpenseGroup>> ListWithMembersAsync(CancellationToken ct = default)
        => await dbContext.ExpenseGroups
            .AsNoTracking()
            .Include(g => g.Members)
            .OrderByDescending(g => g.CreatedAtUtc)
            .ToListAsync(ct);

    public Task AddAsync(ExpenseGroup group, CancellationToken ct = default)
        => dbContext.ExpenseGroups.AddAsync(group, ct).AsTask();
}