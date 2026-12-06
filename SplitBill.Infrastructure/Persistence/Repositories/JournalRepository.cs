using Microsoft.EntityFrameworkCore;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Repositories;

internal sealed class JournalRepository(SplitBillDbContext dbContext) : IJournalRepository
{
    public Task<JournalEntry?> GetByIdWithLinesAsync(Guid groupId, Guid journalEntryId, CancellationToken ct = default)
        => dbContext.JournalEntries
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.GroupId == groupId && j.JournalEntryId == journalEntryId, ct);

    public Task<JournalEntry?> FindByIdempotencyKeyAsync(Guid groupId, string idempotencyKey, CancellationToken ct = default)
        => dbContext.JournalEntries
            .AsNoTracking()
            .Include(j => j.Lines)
            .FirstOrDefaultAsync(j => j.GroupId == groupId && j.IdempotencyKey == idempotencyKey, ct);

    public async Task<IReadOnlyList<JournalEntry>> ListByGroupWithLinesAsync(Guid groupId, CancellationToken ct = default)
        => await dbContext.JournalEntries
            .AsNoTracking()
            .Include(j => j.Lines)
            .Where(j => j.GroupId == groupId)
            .OrderByDescending(j => j.CreatedAtUtc)
            .ToListAsync(ct);

    public Task AddAsync(JournalEntry entry, CancellationToken ct = default)
        => dbContext.JournalEntries.AddAsync(entry, ct).AsTask();
}