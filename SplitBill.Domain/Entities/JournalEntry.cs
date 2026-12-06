using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.Entities;

// LEARN: JournalEntry is an immutable append-only aggregate (except for transitioning Posted -> Reversed).
// Financial records are never deleted or edited in place; mistakes are corrected via Reversal entries.
public sealed class JournalEntry
{
    private readonly List<LedgerLine> _lines = [];

    public Guid JournalEntryId { get; private set; }
    public Guid GroupId { get; private set; }
    public JournalEntryType EntryType { get; private set; }
    public JournalEntryStatus Status { get; private set; }
    public string Title { get; private set; }
    public string IdempotencyKey { get; private set; }
    public Guid? ReversedEntryId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public IReadOnlyList<LedgerLine> Lines => _lines.AsReadOnly();

    private JournalEntry(
        Guid journalEntryId,
        Guid groupId,
        JournalEntryType entryType,
        string title,
        string idempotencyKey,
        Guid? reversedEntryId,
        DateTimeOffset createdAtUtc,
        List<LedgerLine> lines)
    {
        JournalEntryId = journalEntryId;
        GroupId = groupId;
        EntryType = entryType;
        Status = JournalEntryStatus.Posted;
        Title = title;
        IdempotencyKey = idempotencyKey;
        ReversedEntryId = reversedEntryId;
        CreatedAtUtc = createdAtUtc;
        _lines.AddRange(lines);
    }

    internal static JournalEntry CreatePosted(
        Guid groupId,
        JournalEntryType entryType,
        string title,
        string idempotencyKey,
        Guid? reversedEntryId,
        DateTimeOffset createdAtUtc,
        Func<Guid, List<LedgerLine>> lineFactory)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new DomainException(
                DomainErrorCode.InvalidIdempotencyKey,
                "IdempotencyKey is required for all journal entries.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException(
                DomainErrorCode.InvalidTitle,
                "Journal entry title cannot be empty.");
        }

        var entryId = Guid.NewGuid();
        var lines = lineFactory(entryId);

        // LEARN: The core double-entry invariant: an unbalanced JournalEntry cannot even be constructed.
        if (lines.Count < 2 || lines.Sum(l => l.SignedAmount) != 0m)
        {
            throw new DomainException(
                DomainErrorCode.UnbalancedJournalEntry,
                "Journal entry lines must contain at least 2 lines and sum to exactly 0.00.");
        }

        return new JournalEntry(
            entryId,
            groupId,
            entryType,
            title.Trim(),
            idempotencyKey.Trim(),
            reversedEntryId,
            createdAtUtc,
            lines);
    }

    internal void MarkReversed()
    {
        if (EntryType == JournalEntryType.Reversal)
        {
            throw new DomainException(
                DomainErrorCode.CannotReverseReversalEntry,
                "A reversal entry cannot itself be reversed.",
                new Dictionary<string, object?> { ["journalEntryId"] = JournalEntryId });
        }

        if (Status == JournalEntryStatus.Reversed)
        {
            throw new DomainException(
                DomainErrorCode.EntryAlreadyReversed,
                $"Journal entry '{JournalEntryId}' has already been reversed.",
                new Dictionary<string, object?> { ["journalEntryId"] = JournalEntryId });
        }

        Status = JournalEntryStatus.Reversed;
    }

#pragma warning disable CS8618
    private JournalEntry() { }
#pragma warning restore CS8618
}