using SplitBill.Domain.Enums;

namespace SplitBill.Application.DTOs;

// LEARN: Keep Application DTOs aligned 1:1 with your MAUI client's LedgerDtos.cs.
// Returning DTOs (never raw Domain entities) stops EF Core tracking leaks and lets your API
// shape evolve independently of internal entity methods.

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