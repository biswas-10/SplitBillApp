using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.Entities;

public sealed class ExpenseGroup
{
    private readonly List<MemberAccount> _members = [];

    public Guid GroupId { get; private set; }
    public string Name { get; private set; }
    public CurrencyCode Currency { get; private set; }
    public GroupStatus Status { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyList<MemberAccount> Members => _members.AsReadOnly();

#pragma warning disable CS8618
    private ExpenseGroup() { }
#pragma warning restore CS8618

    private ExpenseGroup(
        Guid groupId,
        string name,
        CurrencyCode currency,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        IEnumerable<MemberAccount> members)
    {
        GroupId = groupId;
        Name = name;
        Currency = currency;
        Status = GroupStatus.Active;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
        _members.AddRange(members);
    }

    public static ExpenseGroup Create(
        string name,
        CurrencyCode currency,
        UserAccount creator,
        IEnumerable<UserAccount>? invitedUsers = null,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException(
                DomainErrorCode.InvalidGroupName,
                "Group name cannot be empty.");
        }

        ArgumentNullException.ThrowIfNull(creator);

        var groupId = Guid.NewGuid();
        var seenUserIds = new HashSet<Guid> { creator.UserId };
        var accounts = new List<MemberAccount>
        {
            MemberAccount.CreateAcceptedCreator(groupId, creator, currency)
        };

        if (invitedUsers is not null)
        {
            foreach (var invited in invitedUsers)
            {
                ArgumentNullException.ThrowIfNull(invited);

                if (!seenUserIds.Add(invited.UserId))
                {
                    throw new DomainException(
                        DomainErrorCode.DuplicateGroupMember,
                        $"User '@{invited.Username}' cannot be invited more than once.",
                        new Dictionary<string, object?> { ["username"] = invited.Username });
                }

                accounts.Add(MemberAccount.CreatePendingInvite(groupId, invited, currency));
            }
        }

        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();
        return new ExpenseGroup(groupId, name.Trim(), currency, creator.UserId, utcNow, accounts);
    }

    public MemberAccount InviteUser(UserAccount invitedUser)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(invitedUser);

        var existing = _members.FirstOrDefault(m => m.UserId == invitedUser.UserId);
        if (existing is not null)
        {
            existing.Reinvite();
            return existing;
        }

        var account = MemberAccount.CreatePendingInvite(GroupId, invitedUser, Currency);
        _members.Add(account);
        return account;
    }

    public MemberAccount AcceptInvitation(Guid userId)
    {
        EnsureActive();
        var member = GetMemberByUserIdOrThrow(userId);
        member.AcceptInvitation();
        return member;
    }

    public MemberAccount DeclineInvitation(Guid userId)
    {
        EnsureActive();
        var member = GetMemberByUserIdOrThrow(userId);
        member.DeclineInvitation();
        return member;
    }

    public void FreezeMember(Guid accountId)
    {
        EnsureActive();
        GetMemberOrThrow(accountId).Freeze();
    }

    public void UnfreezeMember(Guid accountId)
    {
        EnsureActive();
        GetMemberOrThrow(accountId).Unfreeze();
    }

    public void Archive()
    {
        Status = GroupStatus.Archived;
    }

    internal void EnsureActive()
    {
        if (Status == GroupStatus.Archived)
        {
            throw new DomainException(
                DomainErrorCode.GroupArchived,
                $"Group '{GroupId}' is archived and cannot be modified.",
                new Dictionary<string, object?> { ["groupId"] = GroupId });
        }
    }

    internal MemberAccount GetMemberOrThrow(Guid accountId)
    {
        var member = _members.FirstOrDefault(m => m.AccountId == accountId);
        if (member is null)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                $"Account '{accountId}' does not belong to group '{GroupId}'.",
                new Dictionary<string, object?>
                {
                    ["accountId"] = accountId,
                    ["groupId"] = GroupId
                });
        }

        return member;
    }

    internal MemberAccount GetMemberByUserIdOrThrow(Guid userId)
    {
        var member = _members.FirstOrDefault(m => m.UserId == userId);
        if (member is null)
        {
            throw new DomainException(
                DomainErrorCode.MemberNotFound,
                $"User '{userId}' is not a member of group '{GroupId}'.",
                new Dictionary<string, object?>
                {
                    ["userId"] = userId,
                    ["groupId"] = GroupId
                });
        }

        return member;
    }

    internal void EnsureGroupBalancedInvariant()
    {
        var totalNet = _members.Sum(m => m.NetBalance);
        if (totalNet != 0m)
        {
            throw new DomainException(
                DomainErrorCode.GroupBalanceInvariantViolated,
                $"Group '{GroupId}' net balance sum drifted to '{totalNet}' instead of 0.00.");
        }
    }
}
