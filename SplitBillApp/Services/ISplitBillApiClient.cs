using SplitBillApp.Models;

namespace SplitBillApp.Services;

public interface ISplitBillApiClient
{
    Task<ExpenseGroupDto> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseGroupDto>> GetGroupsAsync(CancellationToken ct = default);
    Task<ExpenseGroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default);
    Task<MemberAccountDto> AddMemberAsync(Guid groupId, AddMemberRequest request, CancellationToken ct = default);
    Task<MemberAccountDto> FreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default);
    Task<MemberAccountDto> UnfreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default);
    Task<ExpenseGroupDto> ArchiveGroupAsync(Guid groupId, CancellationToken ct = default);
    Task<IReadOnlyList<JournalEntryDto>> GetJournalAsync(Guid groupId, CancellationToken ct = default);

    // LEARN: Mutating ledger operations require a caller-supplied idempotencyKey!
    // Never generate a new Guid inside the HTTP client—otherwise a network retry from the
    // ViewModel would generate a different key and double-post the expense/settlement.
    Task<JournalEntryDto> PostExpenseAsync(
        Guid groupId,
        CreateExpenseRequest request,
        string idempotencyKey,
        CancellationToken ct = default);

    Task<JournalEntryDto> PostSettlementAsync(
        Guid groupId,
        RecordSettlementRequest request,
        string idempotencyKey,
        CancellationToken ct = default);

    Task<JournalEntryDto> ReverseJournalEntryAsync(
        Guid groupId,
        Guid journalEntryId,
        string idempotencyKey,
        CancellationToken ct = default);
}
