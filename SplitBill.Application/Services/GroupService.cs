using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.DTOs;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Entities;
using SplitBill.Domain.Services;

namespace SplitBill.Application.Services;

public sealed class GroupService(
    IGroupRepository groupRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<ExpenseGroupDto> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var currentUser = string.IsNullOrWhiteSpace(request.CurrentUserDisplayName)
            ? "You"
            : request.CurrentUserDisplayName;

        var group = ExpenseGroup.Create(
            request.Name,
            request.Currency,
            currentUser,
            request.MemberNames ?? [],
            timeProvider);

        await groupRepository.AddAsync(group, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return group.ToDto();
    }

    public async Task<IReadOnlyList<ExpenseGroupDto>> ListGroupsAsync(CancellationToken ct = default)
    {
        var groups = await groupRepository.ListWithMembersAsync(ct);
        return groups.Select(g => g.ToDto()).ToList();
    }

    public async Task<ExpenseGroupDetailDto> GetGroupDetailAsync(Guid groupId, CancellationToken ct = default)
    {
        var group = await groupRepository.GetByIdWithMembersAsync(groupId, ct)
            ?? throw new NotFoundException("ExpenseGroup", groupId);

        // LEARN: DebtSimplifier runs purely in memory over the authoritative MemberAccount.NetBalance values.
        var suggestions = DebtSimplifier.Simplify(group.Members);
        return group.ToDetailDto(suggestions);
    }

    public async Task<MemberAccountDto> AddMemberAsync(Guid groupId, AddMemberRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            var member = group.AddMember(request.DisplayName);
            await unitOfWork.SaveChangesAsync(token);
            return member.ToDto();
        }, ct);
    }

    public async Task<MemberAccountDto> FreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            group.FreezeMember(accountId);
            await unitOfWork.SaveChangesAsync(token);

            var member = group.Members.Single(m => m.AccountId == accountId);
            return member.ToDto();
        }, ct);
    }

    public async Task<MemberAccountDto> UnfreezeMemberAsync(Guid groupId, Guid accountId, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            group.UnfreezeMember(accountId);
            await unitOfWork.SaveChangesAsync(token);

            var member = group.Members.Single(m => m.AccountId == accountId);
            return member.ToDto();
        }, ct);
    }

    public async Task<ExpenseGroupDto> ArchiveGroupAsync(Guid groupId, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var group = await groupRepository.GetByIdWithMembersAsync(groupId, token)
                ?? throw new NotFoundException("ExpenseGroup", groupId);

            group.Archive();
            await unitOfWork.SaveChangesAsync(token);
            return group.ToDto();
        }, ct);
    }
}