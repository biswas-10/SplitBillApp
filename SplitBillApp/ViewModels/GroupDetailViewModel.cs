
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed record MemberAccountItem(
    Guid AccountId,
    string DisplayName,
    AccountStatus Status,
    decimal NetBalance,
    string Currency,
    bool IsCurrentUser)
{
    public string StatusLabel => Status == AccountStatus.Frozen ? "Frozen" : "Active";
    public string NetBalanceDisplay => NetBalance switch
    {
        > 0.009m => $"+{Currency} {NetBalance:N2}",
        < -0.009m => $"-{Currency} {Math.Abs(NetBalance):N2}",
        _ => $"{Currency} 0.00"
    };
}

public sealed record SuggestedSettlementItem(
    Guid FromAccountId,
    string FromName,
    Guid ToAccountId,
    string ToName,
    decimal Amount,
    string Currency)
{
    public string Instruction => $"{FromName} pays {ToName}";
    public string AmountDisplay => $"{Currency} {Amount:N2}";
}

public partial class GroupDetailViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ISplitLedgerApiService _apiService;
    private Guid _groupId;

    public ObservableCollection<MemberAccountItem> Members { get; } = [];
    public ObservableCollection<SuggestedSettlementItem> SuggestedSettlements { get; } = [];
    public ObservableCollection<JournalEntryItemViewModel> JournalEntries { get; } = [];

    [ObservableProperty]
    private string _groupName = "Loading...";

    [ObservableProperty]
    private string _currency = "NPR";

    [ObservableProperty]
    private bool _isBalancesTabSelected = true;

    [ObservableProperty]
    private bool _isLedgerTabSelected;

    [ObservableProperty]
    private bool _hasSuggestedSettlements;

    public GroupDetailViewModel(ISplitLedgerApiService apiService)
    {
        _apiService = apiService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("GroupId", out var raw) && raw is Guid id)
        {
            _groupId = id;
        }
    }

    [RelayCommand]
    public async Task LoadGroupDetailAsync()
    {
        if (_groupId == Guid.Empty || IsBusy) return;

        try
        {
            IsBusy = true;
            DismissError();

            var detail = await _apiService.GetGroupDetailAsync(_groupId);

            GroupName = detail.Name;
            Currency = detail.Currency;

            Members.Clear();
            foreach (var m in detail.Members)
            {
                Members.Add(new MemberAccountItem(
                    m.AccountId,
                    m.DisplayName,
                    m.Status,
                    m.NetBalance,
                    detail.Currency,
                    m.IsCurrentUser));
            }

            SuggestedSettlements.Clear();
            foreach (var s in detail.SuggestedSettlements)
            {
                SuggestedSettlements.Add(new SuggestedSettlementItem(
                    s.FromAccountId,
                    s.FromName,
                    s.ToAccountId,
                    s.ToName,
                    s.Amount,
                    s.Currency));
            }
            HasSuggestedSettlements = SuggestedSettlements.Count > 0;

            JournalEntries.Clear();
            foreach (var e in detail.JournalEntries)
            {
                JournalEntries.Add(new JournalEntryItemViewModel(e));
            }
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Unable to Load Group Details", ex.Message);
        }
        finally
        {
            IsBusy = false;
            IsRefreshing = false;
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsRefreshing = true;
        await LoadGroupDetailAsync();
    }

    [RelayCommand]
    private void SelectTab(string tabName)
    {
        IsBalancesTabSelected = tabName == "Balances";
        IsLedgerTabSelected = tabName == "Ledger";
    }

    [RelayCommand]
    private async Task ReverseEntryAsync(JournalEntryItemViewModel? entry)
    {
        if (entry is null || !entry.CanReverse || IsBusy) return;

        bool confirmed = await Shell.Current.DisplayAlertAsync(
            "Reverse Journal Entry?",
            $"This will post an offsetting reversal entry for '{entry.Title}' ({entry.TotalAmountDisplay}). Ledger history remains immutable.",
            "Post Reversal",
            "Cancel");

        if (!confirmed) return;

        try
        {
            IsBusy = true;
            DismissError();

            var idempotencyKey = Guid.NewGuid();
            await _apiService.ReverseJournalEntryAsync(_groupId, entry.EntryId, idempotencyKey);

            // Reload full group state so member balances, settlements, and audit feed update atomically
            IsBusy = false;
            await LoadGroupDetailAsync();
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Reversal Failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenAddExpenseAsync()
    {
        await Shell.Current.GoToAsync(
            nameof(Views.AddExpensePage),
            new Dictionary<string, object> { ["GroupId"] = _groupId });
    }

    [RelayCommand]
    private async Task OpenRecordSettlementAsync()
    {
        await Shell.Current.GoToAsync(
            nameof(Views.RecordSettlementPage),
            new Dictionary<string, object> { ["GroupId"] = _groupId });
    }
}