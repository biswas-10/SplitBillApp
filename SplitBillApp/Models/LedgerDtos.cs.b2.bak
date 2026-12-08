namespace SplitBillApp.Models;

// LEARN: Enum names match SplitBill.Domain.Enums 1:1 so JsonStringEnumConverter
// serializes/deserializes cleanly without magic strings or integer drift.
public enum CurrencyCode
{
    NPR = 1,
    USD = 2,
    INR = 3,
    EUR = 4
}

public enum GroupStatus
{
    Active = 1,
    Archived = 2
}

public enum AccountStatus
{
    Active = 1,
    Frozen = 2
}

public enum SplitMode
{
    Equal = 1,
    Exact = 2
}

public enum JournalEntryType
{
    ExpenseSplit = 1,
    Settlement = 2,
    Reversal = 3
}

public enum JournalEntryStatus
{
    Posted = 1,
    Reversed = 2
}

public enum LedgerDirection
{
    Credit = 1,
    Debit = 2
}

// --- Response DTOs ---

public sealed record ExpenseGroupDto(
    Guid GroupId,
    string Name,
    CurrencyCode Currency,
    GroupStatus Status,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<MemberAccountDto> Members);

public sealed record ExpenseGroupDetailDto(
    Guid GroupId,
    string Name,
    CurrencyCode Currency,
    GroupStatus Status,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<MemberAccountDto> Members,
    IReadOnlyList<SuggestedSettlementDto> SuggestedSettlements);

public sealed record MemberAccountDto(
    Guid AccountId,
    Guid GroupId,
    string DisplayName,
    bool IsCurrentUser,
    CurrencyCode Currency,
    decimal NetBalance,
    AccountStatus Status);

public sealed record SuggestedSettlementDto(
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount);

public sealed record LedgerLineDto(
    Guid LedgerLineId,
    Guid AccountId,
    LedgerDirection Direction,
    decimal Amount,
    decimal SignedAmount);

public sealed record JournalEntryDto(
    Guid JournalEntryId,
    Guid GroupId,
    JournalEntryType EntryType,
    JournalEntryStatus Status,
    string Title,
    string IdempotencyKey,
    Guid? ReversedEntryId,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<LedgerLineDto> Lines);

// --- Request DTOs ---

public sealed record CreateGroupRequest(
    string Name,
    CurrencyCode Currency,
    IReadOnlyList<string> MemberNames,
    string? CurrentUserDisplayName = null);

public sealed record AddMemberRequest(string DisplayName);

public sealed record ExpenseSplitAllocationRequest(Guid AccountId, decimal Amount);

public sealed record CreateExpenseRequest(
    Guid GroupId,
    string Title,
    decimal TotalAmount,
    Guid PaidByAccountId,
    SplitMode SplitMode,
    IReadOnlyList<ExpenseSplitAllocationRequest> Allocations);

public sealed record RecordSettlementRequest(
    Guid GroupId,
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount);
