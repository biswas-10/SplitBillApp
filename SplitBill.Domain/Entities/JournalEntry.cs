using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.Entities;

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
    public Guid CreatedByUserId { get; private set; }
    public string CreatedByUsername { get; private set; }
    public Guid? ReversedByUserId { get; private set; }
    public string? ReversedByUsername { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public IReadOnlyList<LedgerLine> Lines => _lines.AsReadOnly();

#pragma warning disable CS8618
    private JournalEntry() { }
#pragma warning restore CS8618

    private JournalEntry(
        Guid journalEntryId,
        Guid groupId,
        JournalEntryType entryType,
        string title,
        string idempotencyKey,
        Guid? reversedEntryId,
        Guid createdByUserId,
        string createdByUsername,
        Guid? reversedByUserId,
        string? reversedByUsername,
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
        CreatedByUserId = createdByUserId;
        CreatedByUsername = createdByUsername;
        ReversedByUserId = reversedByUserId;
        ReversedByUsername = reversedByUsername;
        CreatedAtUtc = createdAtUtc;
        _lines.AddRange(lines);
    }

    internal static JournalEntry CreatePosted(
        Guid groupId,
        JournalEntryType entryType,
        string title,
        string idempotencyKey,
        Guid? reversedEntryId,
        Guid createdByUserId,
        string createdByUsername,
        Guid? reversedByUserId,
        string? reversedByUsername,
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

        if (createdByUserId == Guid.Empty)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                "CreatedByUserId is required.");
        }

        var normalizedActor = UserAccount.NormalizeUsername(createdByUsername);
        var normalizedReversedBy = reversedByUsername is null
            ? null
            : UserAccount.NormalizeUsername(reversedByUsername);

        var entryId = Guid.NewGuid();
        var lines = lineFactory(entryId);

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
            createdByUserId,
            normalizedActor,
            reversedByUserId,
            normalizedReversedBy,
            createdAtUtc,
            lines);
    }

    internal void MarkReversed(Guid reversedByUserId, string reversedByUsername)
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

        if (reversedByUserId == Guid.Empty)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                "ReversedByUserId is required.");
        }

        Status = JournalEntryStatus.Reversed;
        ReversedByUserId = reversedByUserId;
        ReversedByUsername = UserAccount.NormalizeUsername(reversedByUsername);
    }
}
