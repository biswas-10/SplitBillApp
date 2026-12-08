using System.Collections.ObjectModel;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed class GroupsOverviewViewModel : BaseViewModel
{
    private readonly ISplitBillApiClient _apiClient;
    private bool _isRefreshing;

    public ObservableCollection<ExpenseGroupDto> Groups { get; } = [];

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public ICommand LoadGroupsCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand GoToCreateGroupCommand { get; }
    public ICommand OpenGroupCommand { get; }

    public GroupsOverviewViewModel(ISplitBillApiClient apiClient)
    {
        _apiClient = apiClient;
        Title = "SplitBill Groups";

        LoadGroupsCommand = new AsyncCommand(LoadGroupsAsync);
        RefreshCommand = new AsyncCommand(RefreshGroupsAsync);
        GoToCreateGroupCommand = new AsyncCommand(() => Shell.Current.GoToAsync("CreateGroupPage"));
        OpenGroupCommand = new AsyncCommand<ExpenseGroupDto>(OpenGroupAsync);
    }

    public Task LoadGroupsAsync() => RunBusyAsync(async () =>
    {
        var items = await _apiClient.GetGroupsAsync();
        Groups.Clear();
        foreach (var group in items)
        {
            Groups.Add(group);
        }
    });

    private async Task RefreshGroupsAsync()
    {
        IsRefreshing = true;
        try
        {
            await LoadGroupsAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private static Task OpenGroupAsync(ExpenseGroupDto? group)
    {
        if (group is null)
        {
            return Task.CompletedTask;
        }

        return Shell.Current.GoToAsync($"GroupDetailPage?groupId={group.GroupId}");
    }
}
