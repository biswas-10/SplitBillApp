namespace SplitBill.Application.Abstractions.Realtime;

public interface IGroupRealtimeNotifier
{
    Task NotifyGroupUpdatedAsync(Guid groupId, CancellationToken ct = default);
}
