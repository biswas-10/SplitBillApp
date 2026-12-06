using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public partial class CreateGroupViewModel : BaseViewModel
{
    private readonly ISplitLedgerApiService _apiService;

    public IReadOnlyList<string> AvailableCurrencies { get; } = ["NPR", "USD", "INR", "EUR"];
    public ObservableCollection<string> MemberNames { get; } = [];

    [ObservableProperty]
    private string _groupName = string.Empty;

    [ObservableProperty]
    private string _selectedCurrency = "NPR";

    [ObservableProperty]
    private string _newMemberName = string.Empty;

    [ObservableProperty]
    private bool _canCreateGroup;

    public CreateGroupViewModel(ISplitLedgerApiService apiService)
    {
        _apiService = apiService;
    }

    [RelayCommand]
    private void AddMember()
    {
        DismissError();
        var trimmed = NewMemberName?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) return;

        if (MemberNames.Any(m => string.Equals(m, trimmed, StringComparison.OrdinalIgnoreCase)) ||
            string.Equals(trimmed, "You (Aarav)", StringComparison.OrdinalIgnoreCase))
        {
            SetGenericError("Duplicate Member", $"'{trimmed}' is already in the initial member list.");
            return;
        }

        MemberNames.Add(trimmed);
        NewMemberName = string.Empty;
        UpdateCanCreate();
    }

    [RelayCommand]
    private void RemoveMember(string? memberName)
    {
        if (string.IsNullOrWhiteSpace(memberName)) return;
        MemberNames.Remove(memberName);
        UpdateCanCreate();
    }

    [RelayCommand]
    private async Task CreateGroupAsync()
    {
        if (IsBusy || !CanCreateGroup) return;

        try
        {
            IsBusy = true;
            DismissError();

            var request = new CreateGroupRequest(
                GroupName.Trim(),
                SelectedCurrency,
                MemberNames.ToList());

            await _apiService.CreateGroupAsync(request);
            await Shell.Current.GoToAsync("..");
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Failed to Create Group", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    partial void OnGroupNameChanged(string value) => UpdateCanCreate();
    partial void OnSelectedCurrencyChanged(string value) => UpdateCanCreate();

    private void UpdateCanCreate()
    {
        CanCreateGroup = !IsBusy
            && !string.IsNullOrWhiteSpace(GroupName)
            && !string.IsNullOrWhiteSpace(SelectedCurrency);
    }
}