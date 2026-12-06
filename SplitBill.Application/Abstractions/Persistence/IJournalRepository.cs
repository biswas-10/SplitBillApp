using SplitBill.Domain.Entities;

namespace SplitBill.Application.Abstractions.Persistence;

public interface IJournalRepository
{
    Task<JournalEntry?> GetByIdWithLinesAsync(Guid groupId, Guid journalEntryId, CancellationToken ct = default);
    Task<JournalEntry?> FindByIdempotencyKeyAsync(Guid groupId, string idempotencyKey, CancellationToken ct = default);
    Task<IReadOnlyList<JournalEntry>> ListByGroupWithLinesAsync(Guid groupId, CancellationToken ct = default);
    Task AddAsync(JournalEntry entry, CancellationToken ct = default);
}