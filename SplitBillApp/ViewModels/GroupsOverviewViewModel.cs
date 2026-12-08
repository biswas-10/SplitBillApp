using System.Collections.ObjectModel;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed class GroupsOverviewViewModel : BaseViewModel
{
    private readonly ISplitBillApiClient _apiClient;
    private readonly IAuthSessionService _authSession;
    private readonly IGroupRealtimeService _realtimeService;

    private bool _isRefreshing;
    private bool _isInvitationsOpen;
    private bool _isMenuOpen;
    private string? _statusBanner;

    public ObservableCollection<PendingInvitationDto> PendingInvitations { get; } = [];
    public ObservableCollection<ExpenseGroupDto> Groups { get; } = [];

    public bool HasPendingInvitations => PendingInvitations.Count > 0;
    public bool HasNoPendingInvitations => PendingInvitations.Count == 0;
    public string PendingInviteBadgeText => PendingInvitations.Count > 9 ? "9+" : PendingInvitations.Count.ToString();

    public bool IsInvitationsOpen
    {
        get => _isInvitationsOpen;
        set => SetProperty(ref _isInvitationsOpen, value);
    }

    public bool IsMenuOpen
    {
        get => _isMenuOpen;
        set => SetProperty(ref _isMenuOpen, value);
    }

    public string CurrentDisplayName => _authSession.Current?.DisplayName ?? "Splitify User";
    public string CurrentUsername => _authSession.Current?.Username ?? string.Empty;
    public string CurrentUsernameAt => string.IsNullOrWhiteSpace(CurrentUsername) ? string.Empty : $"@{CurrentUsername}";

    public string? StatusBanner
    {
        get => _statusBanner;
        private set
        {
            if (SetProperty(ref _statusBanner, value))
            {
                OnPropertyChanged(nameof(HasStatusBanner));
            }
        }
    }

    public bool HasStatusBanner => !string.IsNullOrWhiteSpace(StatusBanner);

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public ICommand LoadGroupsCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand GoToCreateGroupCommand { get; }
    public ICommand OpenGroupCommand { get; }
    public ICommand AcceptInvitationCommand { get; }
    public ICommand DeclineInvitationCommand { get; }
    public ICommand ToggleInvitationsCommand { get; }
    public ICommand ToggleMenuCommand { get; }
    public ICommand LogoutCommand { get; }

    public GroupsOverviewViewModel(
        ISplitBillApiClient apiClient,
        IAuthSessionService authSession,
        IGroupRealtimeService realtimeService)
    {
        _apiClient = apiClient;
        _authSession = authSession;
        _realtimeService = realtimeService;
        Title = "Splitify Groups";

        LoadGroupsCommand = new AsyncCommand(LoadGroupsAsync);
        RefreshCommand = new AsyncCommand(RefreshGroupsAsync);
        GoToCreateGroupCommand = new AsyncCommand(() => Shell.Current.GoToAsync("CreateGroupPage"));
        OpenGroupCommand = new AsyncCommand<ExpenseGroupDto>(OpenGroupAsync);
        AcceptInvitationCommand = new AsyncCommand<PendingInvitationDto>(AcceptInvitationAsync);
        DeclineInvitationCommand = new AsyncCommand<PendingInvitationDto>(DeclineInvitationAsync);
        ToggleInvitationsCommand = new Command(() =>
        {
            IsMenuOpen = false;
            IsInvitationsOpen = !IsInvitationsOpen;
        });
        ToggleMenuCommand = new Command(() =>
        {
            IsInvitationsOpen = false;
            IsMenuOpen = !IsMenuOpen;
        });
        LogoutCommand = new AsyncCommand(LogoutAsync);
    }

    public async Task LoadGroupsAsync()
    {
        RaiseProfileProperties();
        await RunBusyAsync(LoadAllCoreAsync);
    }

    private async Task LoadAllCoreAsync()
    {
        var pendingTask = _apiClient.GetPendingInvitationsAsync();
        var groupsTask = _apiClient.GetGroupsAsync();
        await Task.WhenAll(pendingTask, groupsTask);

        PendingInvitations.Clear();
        foreach (var invite in await pendingTask)
        {
            PendingInvitations.Add(invite);
        }
        RaiseInvitationProperties();

        Groups.Clear();
        foreach (var group in await groupsTask)
        {
            var myMembership = group.Members.FirstOrDefault(m => m.IsCurrentUser);
            if (myMembership is null || myMembership.InvitationStatus == InvitationStatus.Accepted)
            {
                Groups.Add(group);
            }
        }
    }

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

    private Task AcceptInvitationAsync(PendingInvitationDto? invite) => RunBusyAsync(async () =>
    {
        if (invite is null) return;
        StatusBanner = null;
        await _apiClient.AcceptInvitationAsync(invite.GroupId);
        StatusBanner = $"Joined '{invite.GroupName}'!";
        await LoadAllCoreAsync();
        if (PendingInvitations.Count == 0)
        {
            IsInvitationsOpen = false;
        }
    });

    private Task DeclineInvitationAsync(PendingInvitationDto? invite) => RunBusyAsync(async () =>
    {
        if (invite is null) return;
        StatusBanner = null;
        await _apiClient.DeclineInvitationAsync(invite.GroupId);
        StatusBanner = $"Rejected invitation to '{invite.GroupName}'.";
        await LoadAllCoreAsync();
        if (PendingInvitations.Count == 0)
        {
            IsInvitationsOpen = false;
        }
    });

    private async Task LogoutAsync()
    {
        IsMenuOpen = false;
        await _realtimeService.DisconnectAsync();
        await _authSession.LogoutAsync();

        if (Application.Current is App app)
        {
            app.SwitchToWelcomePage();
        }
    }

    private Task OpenGroupAsync(ExpenseGroupDto? group)
    {
        if (group is null) return Task.CompletedTask;
        return Shell.Current.GoToAsync($"GroupDetailPage?groupId={group.GroupId}");
    }

    private void RaiseInvitationProperties()
    {
        OnPropertyChanged(nameof(HasPendingInvitations));
        OnPropertyChanged(nameof(HasNoPendingInvitations));
        OnPropertyChanged(nameof(PendingInviteBadgeText));
    }

    private void RaiseProfileProperties()
    {
        OnPropertyChanged(nameof(CurrentDisplayName));
        OnPropertyChanged(nameof(CurrentUsername));
        OnPropertyChanged(nameof(CurrentUsernameAt));
    }
}
