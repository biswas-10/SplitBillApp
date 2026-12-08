using System.Collections.ObjectModel;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed class CreateGroupViewModel : BaseViewModel
{
    private readonly ISplitBillApiClient _apiClient;
    private string _groupName = string.Empty;
    private string _currentUserDisplayName = "You";
    private CurrencyCode _selectedCurrency = CurrencyCode.USD;
    private string _newMemberName = string.Empty;

    public IReadOnlyList<CurrencyCode> AvailableCurrencies { get; } = [CurrencyCode.USD, CurrencyCode.EUR, CurrencyCode.INR, CurrencyCode.NPR];
    public ObservableCollection<string> MemberNames { get; } = [];

    public string GroupName
    {
        get => _groupName;
        set => SetProperty(ref _groupName, value);
    }

    public string CurrentUserDisplayName
    {
        get => _currentUserDisplayName;
        set => SetProperty(ref _currentUserDisplayName, value);
    }

    public CurrencyCode SelectedCurrency
    {
        get => _selectedCurrency;
        set => SetProperty(ref _selectedCurrency, value);
    }

    public string NewMemberName
    {
        get => _newMemberName;
        set => SetProperty(ref _newMemberName, value);
    }

    public ICommand AddMemberNameCommand { get; }
    public ICommand RemoveMemberNameCommand { get; }
    public ICommand CreateGroupCommand { get; }
    public ICommand CancelCommand { get; }

    public CreateGroupViewModel(ISplitBillApiClient apiClient)
    {
        _apiClient = apiClient;
        Title = "Create Group";

        AddMemberNameCommand = new Command(AddMemberName);
        RemoveMemberNameCommand = new Command<string>(RemoveMemberName);
        CreateGroupCommand = new AsyncCommand(CreateGroupAsync);
        CancelCommand = new AsyncCommand(() => Shell.Current.GoToAsync(".."));
    }

    private void AddMemberName()
    {
        ClearError();
        var trimmed = NewMemberName.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            ErrorMessage = "Enter a member name first.";
            return;
        }

        if (string.Equals(trimmed, CurrentUserDisplayName.Trim(), StringComparison.OrdinalIgnoreCase) ||
            MemberNames.Any(n => string.Equals(n, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            ErrorMessage = $"'{trimmed}' is already in the group (case-insensitive).";
            return;
        }

        MemberNames.Add(trimmed);
        NewMemberName = string.Empty;
    }

    private void RemoveMemberName(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            MemberNames.Remove(name);
        }
    }

    private Task CreateGroupAsync() => RunBusyAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(GroupName))
        {
            ErrorMessage = "Group name is required.";
            return;
        }

        var request = new CreateGroupRequest(
            GroupName.Trim(),
            SelectedCurrency,
            MemberNames.ToList(),
            string.IsNullOrWhiteSpace(CurrentUserDisplayName) ? "You" : CurrentUserDisplayName.Trim());

        var created = await _apiClient.CreateGroupAsync(request);
        await Shell.Current.GoToAsync($"../GroupDetailPage?groupId={created.GroupId}");
    });
}

