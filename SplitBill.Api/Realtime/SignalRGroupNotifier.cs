using Microsoft.AspNetCore.SignalR;
using SplitBill.Application.Abstractions.Realtime;

namespace SplitBill.Api.Realtime;

internal sealed class SignalRGroupNotifier(IHubContext<GroupHub> hubContext) : IGroupRealtimeNotifier
{
    public Task NotifyGroupUpdatedAsync(Guid groupId, CancellationToken ct = default)
        => hubContext.Clients
            .Group(GroupHub.GetGroupChannel(groupId))
            .SendAsync("GroupUpdated", groupId, ct);
}
