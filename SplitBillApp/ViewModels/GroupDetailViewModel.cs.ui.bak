using System.Collections.ObjectModel;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed record SuggestedSettlementDisplayItem(
    Guid FromAccountId,
    Guid ToAccountId,
    string FromName,
    string ToName,
    decimal Amount,
    CurrencyCode Currency)
{
    public string SummaryText => $"{FromName} pays {ToName}: {Currency} {Amount:F2}";
}

public sealed class GroupDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ISplitBillApiClient _apiClient;

    // LEARN: Per-entry reversal idempotency keys ensure that if reversing a specific entry
    // fails mid-network, retrying that exact reversal reuses the same Idempotency-Key.
    private readonly Dictionary<Guid, string> _pendingReversalKeys = [];

    private Guid _groupId;
    private ExpenseGroupDetailDto? _group;
    private string _newMemberName = string.Empty;
    private bool _isRefreshing;

    public ObservableCollection<MemberAccountDto> Members { get; } = [];
    public ObservableCollection<SuggestedSettlementDisplayItem> SuggestedSettlements { get; } = [];
    public ObservableCollection<JournalEntryItemViewModel> JournalEntries { get; } = [];

    public Guid GroupId
    {
        get => _groupId;
        private set => SetProperty(ref _groupId, value);
    }

    public ExpenseGroupDetailDto? Group
    {
        get => _group;
        private set
        {
            if (SetProperty(ref _group, value))
            {
                OnPropertyChanged(nameof(GroupName));
                OnPropertyChanged(nameof(Currency));
                OnPropertyChanged(nameof(GroupStatus));
                OnPropertyChanged(nameof(IsArchived));
                OnPropertyChanged(nameof(IsActive));
            }
        }
    }

    public string GroupName => Group?.Name ?? string.Empty;
    public CurrencyCode Currency => Group?.Currency ?? CurrencyCode.NPR;
    public GroupStatus GroupStatus => Group?.Status ?? GroupStatus.Active;
    public bool IsArchived => Group?.Status == GroupStatus.Archived;
    public bool IsActive => Group is not null && Group.Status == GroupStatus.Active;

    public string NewMemberName
    {
        get => _newMemberName;
        set => SetProperty(ref _newMemberName, value);
    }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        set => SetProperty(ref _isRefreshing, value);
    }

    public ICommand LoadCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand AddMemberCommand { get; }
    public ICommand ToggleFreezeMemberCommand { get; }
    public ICommand ArchiveGroupCommand { get; }
    public ICommand GoToAddExpenseCommand { get; }
    public ICommand GoToRecordSettlementCommand { get; }
    public ICommand QuickSettleCommand { get; }
    public ICommand ReverseEntryCommand { get; }

    public GroupDetailViewModel(ISplitBillApiClient apiClient)
    {
        _apiClient = apiClient;
        Title = "Group Detail";

        LoadCommand = new AsyncCommand(LoadGroupAsync);
        RefreshCommand = new AsyncCommand(RefreshAsync);
        AddMemberCommand = new AsyncCommand(AddMemberAsync);
        ToggleFreezeMemberCommand = new AsyncCommand<MemberAccountDto>(ToggleFreezeMemberAsync);
        ArchiveGroupCommand = new AsyncCommand(ArchiveGroupAsync);
        GoToAddExpenseCommand = new AsyncCommand(() =>
            Shell.Current.GoToAsync($"AddExpensePage?groupId={GroupId}"));
        GoToRecordSettlementCommand = new AsyncCommand(() =>
            Shell.Current.GoToAsync($"RecordSettlementPage?groupId={GroupId}"));
        QuickSettleCommand = new AsyncCommand<SuggestedSettlementDisplayItem>(QuickSettleAsync);
        ReverseEntryCommand = new AsyncCommand<JournalEntryItemViewModel>(ReverseEntryAsync);
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("groupId", out var raw) && Guid.TryParse(raw?.ToString(), out var parsed))
        {
            GroupId = parsed;
            _ = LoadGroupAsync();
        }
    }

    public Task LoadGroupAsync()
    {
        if (GroupId == Guid.Empty)
        {
            return Task.CompletedTask;
        }

        return RunBusyAsync(LoadGroupCoreAsync);
    }

    private async Task LoadGroupCoreAsync()
    {
        var detail = await _apiClient.GetGroupDetailAsync(GroupId);
        var journal = await _apiClient.GetJournalAsync(GroupId);

        Group = detail;
        Title = detail.Name;

        var namesById = detail.Members.ToDictionary(m => m.AccountId, m => m.DisplayName);

        Members.Clear();
        foreach (var member in detail.Members)
        {
            Members.Add(member);
        }

        SuggestedSettlements.Clear();
        foreach (var s in detail.SuggestedSettlements)
        {
            var fromName = namesById.TryGetValue(s.FromAccountId, out var fn) ? fn : "?";
            var toName = namesById.TryGetValue(s.ToAccountId, out var tn) ? tn : "?";
            SuggestedSettlements.Add(new SuggestedSettlementDisplayItem(
                s.FromAccountId, s.ToAccountId, fromName, toName, s.Amount, detail.Currency));
        }

        JournalEntries.Clear();
        foreach (var entry in journal)
        {
            JournalEntries.Add(new JournalEntryItemViewModel(entry, detail.Currency, namesById));
        }
    }

    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        try
        {
            await LoadGroupAsync();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private Task AddMemberAsync() => RunBusyAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(NewMemberName))
        {
            ErrorMessage = "Enter a member display name.";
            return;
        }

        await _apiClient.InviteMemberAsync(GroupId, new AddMemberRequest(NewMemberName.Trim()));
        NewMemberName = string.Empty;
        await LoadGroupCoreAsync();
    });

    private Task ToggleFreezeMemberAsync(MemberAccountDto? member) => RunBusyAsync(async () =>
    {
        if (member is null)
        {
            return;
        }

        if (member.Status == AccountStatus.Active)
        {
            await _apiClient.FreezeMemberAsync(GroupId, member.AccountId);
        }
        else
        {
            await _apiClient.UnfreezeMemberAsync(GroupId, member.AccountId);
        }

        await LoadGroupCoreAsync();
    });

    private Task ArchiveGroupAsync() => RunBusyAsync(async () =>
    {
        await _apiClient.ArchiveGroupAsync(GroupId);
        await LoadGroupCoreAsync();
    });

    private Task QuickSettleAsync(SuggestedSettlementDisplayItem? suggestion)
    {
        if (suggestion is null)
        {
            return Task.CompletedTask;
        }

        return Shell.Current.GoToAsync(
            $"RecordSettlementPage?groupId={GroupId}&fromAccountId={suggestion.FromAccountId}&toAccountId={suggestion.ToAccountId}&amount={suggestion.Amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
    }

    private async Task ReverseEntryAsync(JournalEntryItemViewModel? item)
    {
        if (item is null || !item.CanReverse)
        {
            return;
        }

        if (!_pendingReversalKeys.TryGetValue(item.JournalEntryId, out var idempotencyKey))
        {
            idempotencyKey = Guid.NewGuid().ToString("N");
            _pendingReversalKeys[item.JournalEntryId] = idempotencyKey;
        }

        var succeeded = await RunBusyAsync(async () =>
        {
            await _apiClient.ReverseJournalEntryAsync(GroupId, item.JournalEntryId, idempotencyKey);
            _pendingReversalKeys.Remove(item.JournalEntryId);
            await LoadGroupCoreAsync();
        });

        // If the server already marked it reversed (e.g., from another device), clear stale key & refresh
        if (!succeeded && HasError && ErrorMessage?.Contains("already been reversed", StringComparison.OrdinalIgnoreCase) == true)
        {
            _pendingReversalKeys.Remove(item.JournalEntryId);
        }
    }
}



