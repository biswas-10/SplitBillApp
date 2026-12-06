namespace SplitBillApp.Models;

public enum AccountStatus
{
    Active,
    Frozen
}

public enum EntryType
{
    ExpenseSplit,
    Settlement,
    Reversal
}

public enum EntryStatus
{
    Posted,
    Reversed
}

public enum SplitMode
{
    Equal,
    Exact
}

public enum LedgerDirection
{
    Debit,
    Credit
}

public sealed record ExpenseGroupSummaryDto(
    Guid GroupId,
    string Name,
    string Currency,
    int MemberCount,
    decimal CurrentUserNetBalance,
    DateTimeOffset CreatedAtUtc);

public sealed record MemberAccountDto(
    Guid AccountId,
    Guid GroupId,
    string DisplayName,
    AccountStatus Status,
    decimal NetBalance,
    bool IsCurrentUser);

public sealed record SuggestedSettlementDto(
    Guid FromAccountId,
    string FromName,
    Guid ToAccountId,
    string ToName,
    decimal Amount,
    string Currency);

public sealed record LedgerLineDto(
    Guid LineId,
    Guid AccountId,
    string AccountName,
    LedgerDirection Direction,
    decimal Amount);

public sealed record JournalEntryDto(
    Guid EntryId,
    Guid GroupId,
    string Title,
    EntryType EntryType,
    EntryStatus Status,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset OccurredAtUtc,
    Guid? ReversedEntryId,
    IReadOnlyList<LedgerLineDto> Lines);

public sealed record GroupDetailDto(
    Guid GroupId,
    string Name,
    string Currency,
    Guid CurrentUserAccountId,
    IReadOnlyList<MemberAccountDto> Members,
    IReadOnlyList<SuggestedSettlementDto> SuggestedSettlements,
    IReadOnlyList<JournalEntryDto> JournalEntries);

public sealed record CreateGroupRequest(
    string Name,
    string Currency,
    IReadOnlyList<string> MemberNames);

public sealed record ExpenseSplitAllocationRequest(
    Guid MemberAccountId,
    decimal Amount);

public sealed record CreateExpenseRequest(
    Guid GroupId,
    string Title,
    decimal TotalAmount,
    Guid PaidByAccountId,
    SplitMode SplitMode,
    IReadOnlyList<ExpenseSplitAllocationRequest> Allocations);

//to add or not?
public sealed record RecordSettlementRequest(
    Guid GroupId,
    Guid PayerAccountId,
    Guid PayeeAccountId,
    decimal Amount);
