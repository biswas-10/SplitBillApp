
using SplitBillApp.Models;

namespace SplitBillApp.Services;

public interface ISplitLedgerApiService
{
    Task<IReadOnlyList<ExpenseGroupSummaryDto>> GetGroupsAsync(CancellationToken ct = default);

    Task<GroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default);

    Task<ExpenseGroupSummaryDto> CreateGroupAsync(
        CreateGroupRequest request,
        CancellationToken ct = default);

    Task<JournalEntryDto> CreateExpenseAsync(
        CreateExpenseRequest request,
        Guid idempotencyKey,
        CancellationToken ct = default);

    Task<JournalEntryDto> RecordSettlementAsync(
        RecordSettlementRequest request,
        Guid idempotencyKey,
        CancellationToken ct = default);

    Task<JournalEntryDto> ReverseJournalEntryAsync(
        Guid groupId,
        Guid entryId,
        Guid idempotencyKey,
        CancellationToken ct = default);
}