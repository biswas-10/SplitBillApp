using SplitBillApp.Models;

namespace SplitBillApp.ViewModels;

public sealed class JournalLineDisplayItem
{
    public Guid LedgerLineId { get; init; }
    public Guid AccountId { get; init; }
    public string AccountName { get; init; } = string.Empty;
    public LedgerDirection Direction { get; init; }
    public decimal Amount { get; init; }
    public decimal SignedAmount { get; init; }
    public CurrencyCode Currency { get; init; }

    public string DirectionCode => Direction == LedgerDirection.Credit ? "CR" : "DR";
    public string FormattedSignedAmount => SignedAmount >= 0m
        ? $"+{Currency} {Amount:F2}"
        : $"-{Currency} {Amount:F2}";
}

public sealed class JournalEntryItemViewModel
{
    public Guid JournalEntryId { get; }
    public Guid GroupId { get; }
    public JournalEntryType EntryType { get; }
    public JournalEntryStatus Status { get; }
    public string Title { get; }
    public string IdempotencyKey { get; }
    public Guid? ReversedEntryId { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public IReadOnlyList<JournalLineDisplayItem> Lines { get; }

    public bool IsReversed => Status == JournalEntryStatus.Reversed;
    public bool IsReversalEntry => EntryType == JournalEntryType.Reversal;
    public bool CanReverse => Status == JournalEntryStatus.Posted && EntryType != JournalEntryType.Reversal;

    public string EntryTypeBadge => EntryType switch
    {
        JournalEntryType.ExpenseSplit => "EXPENSE",
        JournalEntryType.Settlement => "SETTLEMENT",
        JournalEntryType.Reversal => "REVERSAL",
        _ => EntryType.ToString().ToUpperInvariant()
    };

    public string StatusBadge => Status.ToString().ToUpperInvariant();
    public string CreatedAtDisplay => CreatedAtUtc.ToLocalTime().ToString("MMM dd, yyyy HH:mm");

    public JournalEntryItemViewModel(
        JournalEntryDto dto,
        CurrencyCode currency,
        IReadOnlyDictionary<Guid, string> memberNamesById)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ArgumentNullException.ThrowIfNull(memberNamesById);

        JournalEntryId = dto.JournalEntryId;
        GroupId = dto.GroupId;
        EntryType = dto.EntryType;
        Status = dto.Status;
        Title = dto.Title;
        IdempotencyKey = dto.IdempotencyKey;
        ReversedEntryId = dto.ReversedEntryId;
        CreatedAtUtc = dto.CreatedAtUtc;

        Lines = dto.Lines
            .Select(line => new JournalLineDisplayItem
            {
                LedgerLineId = line.LedgerLineId,
                AccountId = line.AccountId,
                AccountName = memberNamesById.TryGetValue(line.AccountId, out var name)
                    ? name
                    : line.AccountId.ToString()[..8],
                Direction = line.Direction,
                Amount = line.Amount,
                SignedAmount = line.SignedAmount,
                Currency = currency
            })
            .ToList();
    }
}
