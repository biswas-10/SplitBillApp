namespace SplitBillApp.Models;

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

public enum InvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3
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

public sealed record UserProfileDto(
    Guid UserId,
    string Username,
    string DisplayName,
    string? PhoneCountryCode = null,
    string? PhoneNumber = null);

public sealed record UsernameCheckDto(
    string Username,
    bool Available);

public sealed record AuthResponse(
    Guid UserId,
    string Username,
    string DisplayName,
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);

public sealed record RegisterRequest(
    string Username,
    string? DisplayName,
    string Password,
    string? PhoneCountryCode = null,
    string? PhoneNumber = null);

public sealed record LoginRequest(
    string Username,
    string Password);

public sealed record ChangeUsernameRequest(string NewUsername);

public sealed record ExpenseGroupDto(
    Guid GroupId,
    string Name,
    CurrencyCode Currency,
    GroupStatus Status,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<MemberAccountDto> Members);

public sealed record ExpenseGroupDetailDto(
    Guid GroupId,
    string Name,
    CurrencyCode Currency,
    GroupStatus Status,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<MemberAccountDto> Members,
    IReadOnlyList<SuggestedSettlementDto> SuggestedSettlements);

public sealed record MemberAccountDto(
    Guid AccountId,
    Guid GroupId,
    Guid UserId,
    string Username,
    string DisplayName,
    bool IsCurrentUser,
    bool IsCreator,
    CurrencyCode Currency,
    decimal NetBalance,
    AccountStatus Status,
    InvitationStatus InvitationStatus);

public sealed record PendingInvitationDto(
    Guid GroupId,
    string GroupName,
    CurrencyCode Currency,
    Guid AccountId,
    string InvitedByUsername,
    string InvitedByDisplayName,
    DateTimeOffset InvitedAtUtc);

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
    Guid CreatedByUserId,
    string CreatedByUsername,
    Guid? ReversedByUserId,
    string? ReversedByUsername,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<LedgerLineDto> Lines);

public sealed record PhoneInviteRequest(string PhoneCountryCode, string PhoneNumber);

public sealed record CreateGroupRequest(
    string Name,
    CurrencyCode Currency,
    IReadOnlyList<string> InvitedUsernames,
    IReadOnlyList<PhoneInviteRequest>? InvitedPhones = null);

public sealed record AddMemberRequest(
    string? Username = null,
    string? PhoneCountryCode = null,
    string? PhoneNumber = null);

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
