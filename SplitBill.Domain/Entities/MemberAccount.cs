using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.Entities;

public sealed class MemberAccount
{
    public Guid AccountId { get; private set; }
    public Guid GroupId { get; private set; }
    public Guid UserId { get; private set; }
    public string Username { get; private set; }
    public string DisplayName { get; private set; }
    public bool IsCreator { get; private set; }
    public CurrencyCode Currency { get; private set; }
    public decimal NetBalance { get; private set; }
    public AccountStatus Status { get; private set; }
    public InvitationStatus InvitationStatus { get; private set; }

#pragma warning disable CS8618
    private MemberAccount() { }
#pragma warning restore CS8618

    private MemberAccount(
        Guid accountId,
        Guid groupId,
        Guid userId,
        string username,
        string displayName,
        bool isCreator,
        CurrencyCode currency,
        InvitationStatus invitationStatus)
    {
        AccountId = accountId;
        GroupId = groupId;
        UserId = userId;
        Username = username;
        DisplayName = displayName;
        IsCreator = isCreator;
        Currency = currency;
        NetBalance = 0.00m;
        Status = AccountStatus.Active;
        InvitationStatus = invitationStatus;
    }

    internal static MemberAccount CreateAcceptedCreator(
        Guid groupId,
        UserAccount creator,
        CurrencyCode currency)
    {
        ArgumentNullException.ThrowIfNull(creator);

        return new MemberAccount(
            Guid.NewGuid(),
            groupId,
            creator.UserId,
            creator.Username,
            creator.DisplayName,
            isCreator: true,
            currency,
            InvitationStatus.Accepted);
    }

    internal static MemberAccount CreatePendingInvite(
        Guid groupId,
        UserAccount invitedUser,
        CurrencyCode currency)
    {
        ArgumentNullException.ThrowIfNull(invitedUser);

        return new MemberAccount(
            Guid.NewGuid(),
            groupId,
            invitedUser.UserId,
            invitedUser.Username,
            invitedUser.DisplayName,
            isCreator: false,
            currency,
            InvitationStatus.Pending);
    }

    internal void AcceptInvitation()
    {
        if (InvitationStatus != InvitationStatus.Pending)
        {
            throw new DomainException(
                DomainErrorCode.InvitationAlreadyResponded,
                $"Invitation for '@{Username}' has already been '{InvitationStatus}'.",
                new Dictionary<string, object?>
                {
                    ["userId"] = UserId,
                    ["username"] = Username,
                    ["invitationStatus"] = InvitationStatus.ToString()
                });
        }

        InvitationStatus = InvitationStatus.Accepted;
    }

    internal void DeclineInvitation()
    {
        if (IsCreator)
        {
            throw new DomainException(
                DomainErrorCode.CreatorCannotDecline,
                "The group creator cannot decline their own group membership.");
        }

        if (InvitationStatus != InvitationStatus.Pending)
        {
            throw new DomainException(
                DomainErrorCode.InvitationAlreadyResponded,
                $"Invitation for '@{Username}' has already been '{InvitationStatus}'.",
                new Dictionary<string, object?>
                {
                    ["userId"] = UserId,
                    ["username"] = Username,
                    ["invitationStatus"] = InvitationStatus.ToString()
                });
        }

        InvitationStatus = InvitationStatus.Declined;
    }

    internal void Reinvite()
    {
        if (InvitationStatus != InvitationStatus.Declined)
        {
            throw new DomainException(
                DomainErrorCode.DuplicateGroupMember,
                $"User '@{Username}' is already a member or has a pending invite in this group.",
                new Dictionary<string, object?> { ["username"] = Username });
        }

        InvitationStatus = InvitationStatus.Pending;
    }

    internal void EnsureCanParticipateInLedger()
    {
        if (InvitationStatus != InvitationStatus.Accepted)
        {
            throw new DomainException(
                DomainErrorCode.InvitationNotAccepted,
                $"Member '@{Username}' ({DisplayName}) has not accepted the group invitation (current status: {InvitationStatus}).",
                new Dictionary<string, object?>
                {
                    ["accountId"] = AccountId,
                    ["userId"] = UserId,
                    ["username"] = Username,
                    ["invitationStatus"] = InvitationStatus.ToString()
                });
        }

        if (Status == AccountStatus.Frozen)
        {
            throw new DomainException(
                DomainErrorCode.AccountFrozen,
                $"Account '@{Username}' ({AccountId}) is frozen.",
                new Dictionary<string, object?>
                {
                    ["accountId"] = AccountId,
                    ["username"] = Username
                });
        }
    }

    internal void Freeze() => Status = AccountStatus.Frozen;

    internal void Unfreeze() => Status = AccountStatus.Active;

    internal void ApplyLedgerDelta(decimal signedAmount)
    {
        NetBalance = decimal.Round(NetBalance + signedAmount, 2, MidpointRounding.AwayFromZero);
    }
}
