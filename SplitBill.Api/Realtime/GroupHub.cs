using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SplitBill.Api.Auth;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Domain.Enums;

namespace SplitBill.Api.Realtime;

[Authorize]
public sealed class GroupHub(IGroupRepository groupRepository) : Hub
{
    public static string GetGroupChannel(Guid groupId) => $"group-{groupId}";

    public async Task JoinGroup(Guid groupId)
    {
        var userId = Context.User?.GetRequiredUserId()
            ?? throw new HubException("Unauthorized.");

        var group = await groupRepository.GetByIdWithMembersAsync(groupId, Context.ConnectionAborted);
        var isAccepted = group?.Members.Any(m =>
            m.UserId == userId && m.InvitationStatus == InvitationStatus.Accepted) == true;

        if (!isAccepted)
        {
            throw new HubException("Only accepted members can subscribe to this group.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupChannel(groupId));
    }

    public Task LeaveGroup(Guid groupId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupChannel(groupId));
}
