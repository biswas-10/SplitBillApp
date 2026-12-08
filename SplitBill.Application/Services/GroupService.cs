using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.Abstractions.Realtime;
using SplitBill.Application.DTOs;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;
using SplitBill.Domain.Services;

namespace SplitBill.Application.Services;

public sealed class GroupService(
    IGroupRepository groupRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IGroupRealtimeNotifier realtimeNotifier,
    TimeProvider timeProvider)
{
    public async Task<ExpenseGroupDto> CreateGroupForUserAsync(
        Guid creatorUserId,
        CreateGroupRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var creator = await userRepository.GetByIdAsync(creatorUserId, ct)
            ?? throw new NotFoundException("UserAccount", creatorUserId, "USER_NOT_FOUND");

        var normalizedInvites = (request.InvitedUsernames ?? [])
            .Where(u => !string.IsNullOrWhiteSpace(u))
            .Select(UserAccount.NormalizeUsername)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var invitedUsers = new List<UserAccount>();
        if (normalizedInvites.Count > 0)
        {
            var foundUsers = await userRepository.GetByUsernamesAsync(normalizedInvites, ct);
            var byUsername = foundUsers.ToDictionary(u => u.Username, StringComparer.Ordinal);

            foreach (var uname in normalizedInvites)
            {
                if (!byUsername.TryGetValue(uname, out var found))
                {
                    throw new NotFoundException("UserAccount", $"@{uname}", "USER_NOT_FOUND");
                }

                invitedUsers.Add(found);
            }
        }

        if (request.InvitedPhones is { Count: > 0 })
        {
            foreach (var phoneInvite in request.InvitedPhones)
            {
                var (code, number) = UserAccount.NormalizeOptionalPhone(
                    phoneInvite.PhoneCountryCode,
                    phoneInvite.PhoneNumber);

                if (code is null || number is null)
                {
                    throw new RequestValidationException("INVALID_PHONE", "Phone country code and 10-digit number are required.");
                }

                var foundByPhone = await userRepository.GetByPhoneAsync(code, number, ct)
                    ?? throw new NotFoundException("UserAccount", $"{code}{number}", "USER_NOT_FOUND");

                if (invitedUsers.All(u => u.UserId != foundByPhone.UserId))
                {
                    invitedUsers.Add(foundByPhone);
                }
            }
        }

        var group = ExpenseGroup.Create(
            request.Name,
            request.Currency,
            creator,
            invitedUsers,
            timeProvider);

        await groupRepository.AddAsync(group, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return group.ToDto(creatorUserId);
    }

    public async Task<IReadOnlyList<ExpenseGroupDto>> ListGroupsForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var groups = await groupRepository.ListForUserWithMembersAsync(userId, ct);
        return groups.Select(g => g.ToDto(userId)).ToList();
    }

    public Task<IReadOnlyList<PendingInvitationDto>> GetPendingInvitationsAsync(Guid userId, CancellationToken ct = default)
        => groupRepository.GetPendingInvitationsForUserAsync(userId, ct);

    public async Task<ExpenseGroupDetailDto> GetGroupDetailAsync(
        Guid groupId,
        Guid currentUserId,
        CancellationToken ct = default)
    {
        var group = await groupRepository.GetByIdWithMembersAsync(groupId, ct)
            ?? throw new NotFoundException("ExpenseGroup", groupId);

        EnsureAcceptedMember(group, currentUserId);

        var suggestions = DebtSimplifier.Simplify(group.Members);
        return group.ToDetailDto(suggestions, currentUserId);
    }

    public async Task<MemberAccountDto> InviteMemberAsync(
        Guid groupId,
        Guid actingUserId,
        AddMemberRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var hasUsername = !string.IsNullOrWhiteSpace(request.Username);
        var hasPhone = !string.IsNullOrWhiteSpace(request.PhoneCountryCode) || !string.IsNullOrWhiteSpace(request.PhoneNumber);

        if (!hasUsername && !hasPhone)
        {
            throw new RequestValidationException(
                "INVALID_INVITE_TARGET",
                "Provide either a registered @username or a phone country code + 10-digit phone number.");
        }

        string? normalizedUsername = hasUsername ? UserAccount.NormalizeUsername(request.Username) : null;
        (string? phoneCode, string? phoneNum) = hasUsername
            ? (null, null)
            : UserAccount.NormalizeOptionalPhone(request.PhoneCountryCode, request.PhoneNumber);

        var dto = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            EnsureAcceptedMember(group, actingUserId);

            var invitedUser = normalizedUsername is not null
                ? await userRepository.GetByUsernameAsync(normalizedUsername, token)
                    ?? throw new NotFoundException("UserAccount", $"@{normalizedUsername}", "USER_NOT_FOUND")
                : await userRepository.GetByPhoneAsync(phoneCode!, phoneNum!, token)
                    ?? throw new NotFoundException("UserAccount", $"{phoneCode}{phoneNum}", "USER_NOT_FOUND");

            var member = group.InviteUser(invitedUser);
            await unitOfWork.SaveChangesAsync(token);
            return member.ToDto(actingUserId);
        }, ct);

        await realtimeNotifier.NotifyGroupUpdatedAsync(groupId, ct);
        return dto;
    }

    public async Task<MemberAccountDto> AcceptInvitationAsync(Guid groupId, Guid userId, CancellationToken ct = default)
    {
        var dto = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            var member = group.AcceptInvitation(userId);
            await unitOfWork.SaveChangesAsync(token);
            return member.ToDto(userId);
        }, ct);

        await realtimeNotifier.NotifyGroupUpdatedAsync(groupId, ct);
        return dto;
    }

    public async Task<MemberAccountDto> DeclineInvitationAsync(Guid groupId, Guid userId, CancellationToken ct = default)
    {
        var dto = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            var member = group.DeclineInvitation(userId);
            await unitOfWork.SaveChangesAsync(token);
            return member.ToDto(userId);
        }, ct);

        await realtimeNotifier.NotifyGroupUpdatedAsync(groupId, ct);
        return dto;
    }

    public async Task<MemberAccountDto> FreezeMemberAsync(
        Guid groupId,
        Guid accountId,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        var dto = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            EnsureAcceptedMember(group, actingUserId);

            group.FreezeMember(accountId);
            await unitOfWork.SaveChangesAsync(token);

            return group.Members.Single(m => m.AccountId == accountId).ToDto(actingUserId);
        }, ct);

        await realtimeNotifier.NotifyGroupUpdatedAsync(groupId, ct);
        return dto;
    }

    public async Task<MemberAccountDto> UnfreezeMemberAsync(
        Guid groupId,
        Guid accountId,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        var dto = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            EnsureAcceptedMember(group, actingUserId);

            group.UnfreezeMember(accountId);
            await unitOfWork.SaveChangesAsync(token);

            return group.Members.Single(m => m.AccountId == accountId).ToDto(actingUserId);
        }, ct);

        await realtimeNotifier.NotifyGroupUpdatedAsync(groupId, ct);
        return dto;
    }

    public async Task<ExpenseGroupDto> ArchiveGroupAsync(
        Guid groupId,
        Guid actingUserId,
        CancellationToken ct = default)
    {
        var dto = await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            EnsureAcceptedMember(group, actingUserId);

            group.Archive();
            await unitOfWork.SaveChangesAsync(token);
            return group.ToDto(actingUserId);
        }, ct);

        await realtimeNotifier.NotifyGroupUpdatedAsync(groupId, ct);
        return dto;
    }

    internal static void EnsureAcceptedMember(ExpenseGroup group, Guid userId)
    {
        var member = group.Members.FirstOrDefault(m => m.UserId == userId);
        if (member is null || member.InvitationStatus != InvitationStatus.Accepted)
        {
            throw new ForbiddenAccessException(
                "Only accepted members of this group can view or modify group data.");
        }
    }
}
