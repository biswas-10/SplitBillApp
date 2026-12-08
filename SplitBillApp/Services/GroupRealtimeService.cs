namespace SplitBillApp.Services;

public interface IGroupRealtimeService : IAsyncDisposable
{
    event Func<Guid, Task>? GroupUpdated;
    Task StartAsync(CancellationToken ct = default);
    Task JoinGroupAsync(Guid groupId, CancellationToken ct = default);
    Task DisconnectAsync(CancellationToken ct = default);
}

public sealed class NoOpGroupRealtimeService : IGroupRealtimeService
{
    public event Func<Guid, Task>? GroupUpdated
    {
        add { }
        remove { }
    }

    public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task JoinGroupAsync(Guid groupId, CancellationToken ct = default) => Task.CompletedTask;
    public Task DisconnectAsync(CancellationToken ct = default) => Task.CompletedTask;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
