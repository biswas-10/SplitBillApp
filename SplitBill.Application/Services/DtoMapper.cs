using SplitBill.Application.DTOs;
using SplitBill.Domain.Entities;
using SplitBill.Domain.ValueObjects;

namespace SplitBill.Application.Services;

internal static class DtoMapper
{
    public static UserProfileDto ToDto(this UserAccount u) => new(
        u.UserId,
        u.Username,
        u.DisplayName,
        u.PhoneCountryCode,
        u.PhoneNumber);

    public static MemberAccountDto ToDto(this MemberAccount m, Guid? currentUserId = null) => new(
        m.AccountId,
        m.GroupId,
        m.UserId,
        m.Username,
        m.DisplayName,
        currentUserId.HasValue ? m.UserId == currentUserId.Value : m.IsCreator,
        m.IsCreator,
        m.Currency,
        m.NetBalance,
        m.Status,
        m.InvitationStatus);

    public static ExpenseGroupDto ToDto(this ExpenseGroup g, Guid? currentUserId = null) => new(
        g.GroupId,
        g.Name,
        g.Currency,
        g.Status,
        g.CreatedByUserId,
        g.CreatedAtUtc,
        g.Members.Select(m => m.ToDto(currentUserId)).ToList());

    public static ExpenseGroupDetailDto ToDetailDto(
        this ExpenseGroup g,
        IReadOnlyList<SuggestedSettlement> suggestions,
        Guid? currentUserId = null) => new(
        g.GroupId,
        g.Name,
        g.Currency,
        g.Status,
        g.CreatedByUserId,
        g.CreatedAtUtc,
        g.Members.Select(m => m.ToDto(currentUserId)).ToList(),
        suggestions.Select(s => new SuggestedSettlementDto(s.FromAccountId, s.ToAccountId, s.Amount)).ToList());

    public static JournalEntryDto ToDto(this JournalEntry e) => new(
        e.JournalEntryId,
        e.GroupId,
        e.EntryType,
        e.Status,
        e.Title,
        e.IdempotencyKey,
        e.ReversedEntryId,
        e.CreatedByUserId,
        e.CreatedByUsername,
        e.ReversedByUserId,
        e.ReversedByUsername,
        e.CreatedAtUtc,
        e.Lines.Select(l => new LedgerLineDto(
            l.LedgerLineId,
            l.AccountId,
            l.Direction,
            l.Amount,
            l.SignedAmount)).ToList());
}
