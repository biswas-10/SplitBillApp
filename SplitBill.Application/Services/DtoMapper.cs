using SplitBill.Application.DTOs;
using SplitBill.Domain.Entities;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Application.Services;

internal static class DtoMapper
{
    public static MemberAccountDto ToDto(this MemberAccount m) => new(
        m.AccountId,
        m.GroupId,
        m.DisplayName,
        m.IsCurrentUser,
        m.Currency,
        m.NetBalance,
        m.Status);

    public static ExpenseGroupDto ToDto(this ExpenseGroup g) => new(
        g.GroupId,
        g.Name,
        g.Currency,
        g.Status,
        g.CreatedAtUtc,
        g.Members.Select(m => m.ToDto()).ToList());

    public static ExpenseGroupDetailDto ToDetailDto(this ExpenseGroup g, IReadOnlyList<SuggestedSettlement> suggestions) => new(
        g.GroupId,
        g.Name,
        g.Currency,
        g.Status,
        g.CreatedAtUtc,
        g.Members.Select(m => m.ToDto()).ToList(),
        suggestions.Select(s => new SuggestedSettlementDto(s.FromAccountId, s.ToAccountId, s.Amount)).ToList());

    public static JournalEntryDto ToDto(this JournalEntry e) => new(
        e.JournalEntryId,
        e.GroupId,
        e.EntryType,
        e.Status,
        e.Title,
        e.IdempotencyKey,
        e.ReversedEntryId,
        e.CreatedAtUtc,
        e.Lines.Select(l => new LedgerLineDto(
            l.LedgerLineId,
            l.AccountId,
            l.Direction,
            l.Amount,
            l.SignedAmount)).ToList());
}