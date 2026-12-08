using SplitBillApp.Models;

namespace SplitBillApp.Services;

public interface ISplitBillApiClient
{
    Task<ExpenseGroupDto> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<ExpenseGroupDto>> GetGroupsAsync(CancellationToken ct = default);
    Task<ExpenseGroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default);
    Task<MemberAccountDto> InviteMemberAsync(Guid groupId, AddMemberRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<PendingInvitationDto>> GetPendingInvitationsAsync(CancellationToken ct = default);
    Task<MemberAccountDto> AcceptInvitationAsync(Guid groupId, CancellationToken ct = default);
    Task<MemberAccountDto> DeclineInvitationAsync(Guid groupId, CancellationToken ct = default);
    Task<MemberAccountDto> FreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default);
    Task<MemberAccountDto> UnfreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default);
    Task<ExpenseGroupDto> ArchiveGroupAsync(Guid groupId, CancellationToken ct = default);
    Task<IReadOnlyList<JournalEntryDto>> GetJournalAsync(Guid groupId, CancellationToken ct = default);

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
