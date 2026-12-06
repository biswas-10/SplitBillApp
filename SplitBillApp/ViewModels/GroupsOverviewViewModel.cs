using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;
using SplitBillApp.Views;

namespace SplitBillApp.ViewModels;

public sealed record GroupSummaryItem(
    Guid GroupId,
    string Name,
    string Currency,
    int MemberCount,
    decimal NetBalance)
{
    public string MemberCountLabel => MemberCount == 1 ? "1 member" : $"{MemberCount} members";

    public string BalanceLabel => NetBalance switch
    {
        > 0.009m => $"+{Currency} {NetBalance:N2}",
        < -0.009m => $"-{Currency} {Math.Abs(NetBalance):N2}",
        _ => $"{Currency} 0.00"
    };

    public string PositionHint => NetBalance switch
    {
        > 0.009m => "You are owed",
        < -0.009m => "You owe",
        _ => "Settled up"
    };
}

public sealed record CurrencyNetSummary(string Currency, decimal OwedToYou, decimal YouOwe)
{
    public string OwedDisplay => $"{Currency} {OwedToYou:N2}";
    public string YouOweDisplay => $"{Currency} {YouOwe:N2}";
}

public partial class GroupsOverviewViewModel : BaseViewModel
{
    private readonly ISplitLedgerApiService _apiService;

    public ObservableCollection<GroupSummaryItem> Groups { get; } = [];
    public ObservableCollection<CurrencyNetSummary> CurrencyTotals { get; } = [];

    [ObservableProperty]
    private string _primaryOwedDisplay = "NPR 0.00";

    [ObservableProperty]
    private string _primaryYouOweDisplay = "NPR 0.00";

    [ObservableProperty]
    private string _secondaryCurrencyHint = string.Empty;

    public GroupsOverviewViewModel(ISplitLedgerApiService apiService)
    {
        _apiService = apiService;
    }

    [RelayCommand]
    public async Task LoadGroupsAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            DismissError();

            var items = await _apiService.GetGroupsAsync();

            Groups.Clear();
            foreach (var g in items)
            {
                Groups.Add(new GroupSummaryItem(
                    g.GroupId,
                    g.Name,
                    g.Currency,
                    g.MemberCount,
                    g.CurrentUserNetBalance));
            }

            UpdateNetPositionHeader(items);
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Unable to Load Groups", ex.Message);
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
        await LoadGroupsAsync();
    }

    [RelayCommand]
    private async Task OpenGroupAsync(GroupSummaryItem? group)
    {
        if (group is null) return;

        await Shell.Current.GoToAsync(
            nameof(GroupDetailPage),
            new Dictionary<string, object> { ["GroupId"] = group.GroupId });
    }

    [RelayCommand]
    private async Task CreateNewGroupAsync()
    {
        await Shell.Current.GoToAsync(nameof(CreateGroupPage));
    }

    private void UpdateNetPositionHeader(IReadOnlyList<ExpenseGroupSummaryDto> items)
    {
        CurrencyTotals.Clear();

        var grouped = items
            .GroupBy(i => i.Currency)
            .Select(grp => new CurrencyNetSummary(
                grp.Key,
                OwedToYou: grp.Where(x => x.CurrentUserNetBalance > 0).Sum(x => x.CurrentUserNetBalance),
                YouOwe: grp.Where(x => x.CurrentUserNetBalance < 0).Sum(x => Math.Abs(x.CurrentUserNetBalance))))
            .ToList();

        foreach (var summary in grouped)
            CurrencyTotals.Add(summary);

        var primary = grouped.FirstOrDefault() ?? new CurrencyNetSummary("NPR", 0m, 0m);
        PrimaryOwedDisplay = primary.OwedDisplay;
        PrimaryYouOweDisplay = primary.YouOweDisplay;

        SecondaryCurrencyHint = grouped.Count > 1
            ? "Also active in: " + string.Join(" · ", grouped.Skip(1).Select(c =>
                $"{c.Currency} (+{c.OwedToYou:N2} / -{c.YouOwe:N2})"))
            : string.Empty;
    }
}