using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.Entities;

public sealed class MemberAccount
{
    public Guid AccountId { get; private set; }
    public Guid GroupId { get; private set; }
    public string DisplayName { get; private set; }
    public bool IsCurrentUser { get; private set; }
    public CurrencyCode Currency { get; private set; }

    // LEARN: NetBalance is a materialized running balance for fast reads and debt simplification.
    // Its setter is private, and ApplyLedgerDelta is 'internal' so ONLY the Domain's ledger engine
    // can change it—guaranteeing NetBalance can never drift from LedgerLines.
    public decimal NetBalance { get; private set; }
    public AccountStatus Status { get; private set; }

    private MemberAccount(
        Guid accountId,
        Guid groupId,
        string displayName,
        bool isCurrentUser,
        CurrencyCode currency)
    {
        AccountId = accountId;
        GroupId = groupId;
        DisplayName = displayName;
        IsCurrentUser = isCurrentUser;
        Currency = currency;
        NetBalance = 0.00m;
        Status = AccountStatus.Active;
    }

    internal static MemberAccount Create(
        Guid groupId,
        string displayName,
        bool isCurrentUser,
        CurrencyCode currency)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException(
                DomainErrorCode.InvalidMemberName,
                "Member display name cannot be empty.");
        }

        return new MemberAccount(
            Guid.NewGuid(),
            groupId,
            displayName.Trim(),
            isCurrentUser,
            currency);
    }

    internal void Freeze() => Status = AccountStatus.Frozen;

    internal void Unfreeze() => Status = AccountStatus.Active;

    internal void ApplyLedgerDelta(decimal signedAmount)
    {
        NetBalance = decimal.Round(NetBalance + signedAmount, 2, MidpointRounding.AwayFromZero);
    }

#pragma warning disable CS8618
    private MemberAccount() { }
#pragma warning restore CS8618
}