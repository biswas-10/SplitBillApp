using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.Abstractions.Realtime;
using SplitBill.Application.DTOs;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;
using SplitBill.Domain.Services;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Application.Services;

public sealed record IdempotentResult<T>(T Value, bool WasReplayed);

public sealed class LedgerService(
    IGroupRepository groupRepository,
    IJournalRepository journalRepository,
    IUnitOfWork unitOfWork,
    IGroupRealtimeNotifier realtimeNotifier,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<JournalEntryDto>> GetJournalAsync(
        Guid groupId,
        Guid currentUserId,
        CancellationToken ct = default)
    {
        var group = await groupRepository.GetByIdWithMembersAsync(groupId, ct)
            ?? throw new NotFoundException("ExpenseGroup", groupId);

        GroupService.EnsureAcceptedMember(group, currentUserId);

        var entries = await journalRepository.ListByGroupWithLinesAsync(group.GroupId, ct);
        return entries.Select(e => e.ToDto()).ToList();
    }

    public async Task<IdempotentResult<JournalEntryDto>> PostExpenseAsync(
        Guid routeGroupId,
        CreateExpenseRequest request,
        string? idempotencyKey,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.GroupId != Guid.Empty && request.GroupId != routeGroupId)
        {
            throw new RequestValidationException("GROUP_ID_MISMATCH", "Route groupId does not match request GroupId.");
        }

        var normalizedKey = RequireIdempotencyKey(idempotencyKey);

        var result = await ExecuteIdempotentAsync(
            routeGroupId,
            normalizedKey,
            JournalEntryType.ExpenseSplit,
            actorUserId,
            async token =>
            {
                var group = await groupRepository.GetByIdWithMembersAsync(routeGroupId, token)
                    ?? throw new NotFoundException("ExpenseGroup", routeGroupId);

                GroupService.EnsureAcceptedMember(group, actorUserId);

                var allocations = request.Allocations ?? [];

                JournalEntry entry = request.SplitMode switch
                {
                    SplitMode.Equal => LedgerDomainService.PostEqualExpense(
                        group,
                        request.Title,
                        request.TotalAmount,
                        request.PaidByAccountId,
                        allocations.Select(a => a.AccountId).ToArray(),
                        normalizedKey,
                        actorUserId,
                        actorUsername,
                        timeProvider),

                    SplitMode.Exact => LedgerDomainService.PostExactExpense(
                        group,
                        request.Title,
                        request.TotalAmount,
                        request.PaidByAccountId,
                        allocations.Select(a => new ExpenseSplitAllocation(a.AccountId, a.Amount)).ToArray(),
                        normalizedKey,
                        actorUserId,
                        actorUsername,
                        timeProvider),

                    _ => throw new RequestValidationException("INVALID_SPLIT_MODE", $"Unsupported split mode '{request.SplitMode}'.")
                };

                await journalRepository.AddAsync(entry, token);
                await unitOfWork.SaveChangesAsync(token);
                return entry;
            },
            ct);

        if (!result.WasReplayed)
        {
            await realtimeNotifier.NotifyGroupUpdatedAsync(routeGroupId, ct);
        }

        return result;
    }

    public async Task<IdempotentResult<JournalEntryDto>> PostSettlementAsync(
        Guid routeGroupId,
        RecordSettlementRequest request,
        string? idempotencyKey,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.GroupId != Guid.Empty && request.GroupId != routeGroupId)
        {
            throw new RequestValidationException("GROUP_ID_MISMATCH", "Route groupId does not match request GroupId.");
        }

        var normalizedKey = RequireIdempotencyKey(idempotencyKey);

        var result = await ExecuteIdempotentAsync(
            routeGroupId,
            normalizedKey,
            JournalEntryType.Settlement,
            actorUserId,
            async token =>
            {
                var group = await groupRepository.GetByIdWithMembersAsync(routeGroupId, token)
                    ?? throw new NotFoundException("ExpenseGroup", routeGroupId);

                GroupService.EnsureAcceptedMember(group, actorUserId);

                var entry = LedgerDomainService.RecordSettlement(
                    group,
                    request.FromAccountId,
                    request.ToAccountId,
                    request.Amount,
                    normalizedKey,
                    actorUserId,
                    actorUsername,
                    timeProvider);

                await journalRepository.AddAsync(entry, token);
                await unitOfWork.SaveChangesAsync(token);
                return entry;
            },
            ct);

        if (!result.WasReplayed)
        {
            await realtimeNotifier.NotifyGroupUpdatedAsync(routeGroupId, ct);
        }

        return result;
    }

    public async Task<IdempotentResult<JournalEntryDto>> ReverseJournalEntryAsync(
        Guid routeGroupId,
        Guid journalEntryId,
        string? idempotencyKey,
        Guid actorUserId,
        string actorUsername,
        CancellationToken ct = default)
    {
        var normalizedKey = RequireIdempotencyKey(idempotencyKey);

        var result = await ExecuteIdempotentAsync(
            routeGroupId,
            normalizedKey,
            JournalEntryType.Reversal,
            actorUserId,
            async token =>
            {
                var group = await groupRepository.GetByIdWithMembersAsync(routeGroupId, token)
                    ?? throw new NotFoundException("ExpenseGroup", routeGroupId);

                GroupService.EnsureAcceptedMember(group, actorUserId);

                var originalEntry = await journalRepository.GetByIdWithLinesAsync(routeGroupId, journalEntryId, token)
                    ?? throw new NotFoundException("JournalEntry", journalEntryId);

                var reversal = LedgerDomainService.ReverseEntry(
                    group,
                    originalEntry,
                    normalizedKey,
                    actorUserId,
                    actorUsername,
                    timeProvider);

                await journalRepository.AddAsync(reversal, token);
                await unitOfWork.SaveChangesAsync(token);
                return reversal;
            },
            ct);

        if (!result.WasReplayed)
        {
            await realtimeNotifier.NotifyGroupUpdatedAsync(routeGroupId, ct);
        }

        return result;
    }

    private async Task<IdempotentResult<JournalEntryDto>> ExecuteIdempotentAsync(
        Guid groupId,
        string normalizedKey,
        JournalEntryType expectedType,
        Guid actorUserId,
        Func<CancellationToken, Task<JournalEntry>> createAndSave,
        CancellationToken ct)
    {
        var existing = await journalRepository.FindByIdempotencyKeyAsync(groupId, normalizedKey, ct);
        if (existing is not null)
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, ct)
                ?? throw new NotFoundException("ExpenseGroup", groupId);
            GroupService.EnsureAcceptedMember(group, actorUserId);

            EnsureIdempotencyTypeMatches(existing, expectedType);
            return new IdempotentResult<JournalEntryDto>(existing.ToDto(), WasReplayed: true);
        }

        try
        {
            var created = await unitOfWork.ExecuteInTransactionAsync(createAndSave, ct);
            return new IdempotentResult<JournalEntryDto>(created.ToDto(), WasReplayed: false);
        }
        catch (DuplicateIdempotencyKeyException)
        {
            var winner = await journalRepository.FindByIdempotencyKeyAsync(groupId, normalizedKey, ct)
                ?? throw new ConcurrencyConflictException("Idempotency race occurred, but winning entry could not be loaded.");

            EnsureIdempotencyTypeMatches(winner, expectedType);
            return new IdempotentResult<JournalEntryDto>(winner.ToDto(), WasReplayed: true);
        }
    }

    private static void EnsureIdempotencyTypeMatches(JournalEntry existing, JournalEntryType expectedType)
    {
        if (existing.EntryType != expectedType)
        {
            throw new RequestValidationException(
                "IDEMPOTENCY_KEY_REUSED_FOR_DIFFERENT_OPERATION",
                $"Idempotency-Key '{existing.IdempotencyKey}' was already used for '{existing.EntryType}'.");
        }
    }

    private static string RequireIdempotencyKey(string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new RequestValidationException(
                "MISSING_IDEMPOTENCY_KEY",
                "The 'Idempotency-Key' HTTP header is required on all mutating ledger operations.");
        }

        return idempotencyKey.Trim();
    }
}
