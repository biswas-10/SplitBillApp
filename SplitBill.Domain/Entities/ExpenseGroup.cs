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
    public DateTimeOffset CreatedAtUtc { get; private set; }

    // LEARN: Exposing AsReadOnly() prevents callers from doing group.Members.Add(...) directly
    // and bypassing case-insensitive duplicate name checks or currency inheritance.
    public IReadOnlyList<MemberAccount> Members => _members.AsReadOnly();

    private ExpenseGroup(
        Guid groupId,
        string name,
        CurrencyCode currency,
        DateTimeOffset createdAtUtc,
        IEnumerable<MemberAccount> members)
    {
        GroupId = groupId;
        Name = name;
        Currency = currency;
        Status = GroupStatus.Active;
        CreatedAtUtc = createdAtUtc;
        _members.AddRange(members);
    }

    // LEARN: Injecting TimeProvider (built into .NET 8/9/10) lets production use UTC system time
    // while unit tests use a deterministic fake clock without custom IDateTimeProvider boilerplate.
    public static ExpenseGroup Create(
        string name,
        CurrencyCode currency,
        string currentUserDisplayName,
        IEnumerable<string> memberNames,
        TimeProvider? timeProvider = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException(
                DomainErrorCode.InvalidGroupName,
                "Group name cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(currentUserDisplayName))
        {
            throw new DomainException(
                DomainErrorCode.InvalidMemberName,
                "Current user display name cannot be empty.");
        }

        ArgumentNullException.ThrowIfNull(memberNames);

        var groupId = Guid.NewGuid();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var accounts = new List<MemberAccount>();

        var trimmedCurrentUser = currentUserDisplayName.Trim();
        seenNames.Add(trimmedCurrentUser);
        accounts.Add(MemberAccount.Create(groupId, trimmedCurrentUser, isCurrentUser: true, currency));

        foreach (var rawName in memberNames)
        {
            if (string.IsNullOrWhiteSpace(rawName))
            {
                throw new DomainException(
                    DomainErrorCode.InvalidMemberName,
                    "Member display name cannot be empty.");
            }

            var trimmed = rawName.Trim();
            if (!seenNames.Add(trimmed))
            {
                throw new DomainException(
                    DomainErrorCode.DuplicateMemberName,
                    $"Duplicate member name '{trimmed}' is not allowed (case-insensitive).",
                    new Dictionary<string, object?> { ["memberName"] = trimmed });
            }

            accounts.Add(MemberAccount.Create(groupId, trimmed, isCurrentUser: false, currency));
        }

        var utcNow = (timeProvider ?? TimeProvider.System).GetUtcNow();
        return new ExpenseGroup(groupId, name.Trim(), currency, utcNow, accounts);
    }

    public MemberAccount AddMember(string displayName)
    {
        EnsureActive();

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException(
                DomainErrorCode.InvalidMemberName,
                "Member display name cannot be empty.");
        }

        var trimmed = displayName.Trim();
        if (_members.Any(m => string.Equals(m.DisplayName, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                DomainErrorCode.DuplicateMemberName,
                $"Duplicate member name '{trimmed}' is not allowed (case-insensitive).",
                new Dictionary<string, object?> { ["memberName"] = trimmed });
        }

        var account = MemberAccount.Create(GroupId, trimmed, isCurrentUser: false, Currency);
        _members.Add(account);
        return account;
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

    internal void EnsureGroupBalancedInvariant()
    {
        // LEARN: Double-entry accounting guarantees the sum of all member net balances in a group
        // is ALWAYS zero. Checking this after every mutation turns silent bugs into loud test failures.
        var totalNet = _members.Sum(m => m.NetBalance);
        if (totalNet != 0m)
        {
            throw new DomainException(
                DomainErrorCode.GroupBalanceInvariantViolated,
                $"Group '{GroupId}' net balance sum drifted to '{totalNet}' instead of 0.00.");
        }
    }

#pragma warning disable CS8618
    private ExpenseGroup() { }
#pragma warning restore CS8618
}

