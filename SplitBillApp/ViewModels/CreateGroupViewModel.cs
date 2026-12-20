using System.Collections.ObjectModel;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed record InvitedFriendItem(
    string DisplayText,
    bool IsPhone,
    string? Username,
    string? PhoneCountryCode,
    string? PhoneNumber);

public sealed class CreateGroupViewModel : BaseViewModel
{
    private readonly ISplitBillApiClient _apiClient;
    private readonly IAuthSessionService _authSession;
    private string _groupName = string.Empty;
    private CurrencyCode _selectedCurrency = CurrencyCode.NPR;
    private string _newInvitedUsername = string.Empty;
    private CountryDialCodeOption _selectedCountryCode;
    private string _newInvitedPhone = string.Empty;

    public IReadOnlyList<CurrencyCode> AvailableCurrencies { get; } = new[] { CurrencyCode.USD, CurrencyCode.EUR, CurrencyCode.INR, CurrencyCode.NPR };
        public IReadOnlyList<CountryDialCodeOption> CountryCodeOptions { get; } =
[
    new("US (+1)", "+1"),
    new("Canada (+1)", "+1"),
    new("India (+91)", "+91"),
    new("Nepal (+977)", "+977")
];

    public ObservableCollection<InvitedFriendItem> InvitedFriends { get; } = [];

    public string CreatorBadgeText
        => $"You (@{_authSession.Current?.Username ?? "you"}) will be the group creator.";

    public string GroupName
    {
        get => _groupName;
        set => SetProperty(ref _groupName, value);
    }

    public CurrencyCode SelectedCurrency
    {
        get => _selectedCurrency;
        set => SetProperty(ref _selectedCurrency, value);
    }

    public string NewInvitedUsername
    {
        get => _newInvitedUsername;
        set => SetProperty(ref _newInvitedUsername, value);
    }

    public CountryDialCodeOption SelectedCountryCode
    {
        get => _selectedCountryCode;
        set => SetProperty(ref _selectedCountryCode, value);
    }

    public string NewInvitedPhone
    {
        get => _newInvitedPhone;
        set
        {
            var digits = new string((value ?? string.Empty).Where(char.IsDigit).Take(10).ToArray());
            SetProperty(ref _newInvitedPhone, digits);
        }
    }

    public ICommand AddInviteByUsernameCommand { get; }
    public ICommand AddInviteByPhoneCommand { get; }
    public ICommand RemoveInviteCommand { get; }
    public ICommand CreateGroupCommand { get; }
    public ICommand CancelCommand { get; }

    public CreateGroupViewModel(ISplitBillApiClient apiClient, IAuthSessionService authSession)
    {
        _apiClient = apiClient;
        _authSession = authSession;
        _selectedCountryCode = CountryCodeOptions[0];
        Title = "Create Group";

        AddInviteByUsernameCommand = new Command(AddInviteByUsername);
        AddInviteByPhoneCommand = new Command(AddInviteByPhone);
        RemoveInviteCommand = new Command<InvitedFriendItem>(RemoveInvite);
        CreateGroupCommand = new AsyncCommand(CreateGroupAsync);
        CancelCommand = new AsyncCommand(() => Shell.Current.GoToAsync(".."));
    }

    private void AddInviteByUsername()
    {
        ClearError();
        var normalized = NewInvitedUsername.Trim().TrimStart('@').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            ErrorMessage = "Enter a friend's @username first.";
            return;
        }

        if (string.Equals(normalized, _authSession.Current?.Username, StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "You are already the creator of this group.";
            return;
        }

        if (InvitedFriends.Any(i => !i.IsPhone && string.Equals(i.Username, normalized, StringComparison.OrdinalIgnoreCase)))
        {
            ErrorMessage = $"@{normalized} is already in your invite list.";
            return;
        }

        InvitedFriends.Add(new InvitedFriendItem($"@{normalized}", false, normalized, null, null));
        NewInvitedUsername = string.Empty;
    }

    private void AddInviteByPhone()
    {
        ClearError();
        if (NewInvitedPhone.Length != 10)
        {
            ErrorMessage = "Enter a valid 10-digit phone number.";
            return;
        }

        var code = SelectedCountryCode.Code;
        if (InvitedFriends.Any(i => i.IsPhone && i.PhoneCountryCode == code && i.PhoneNumber == NewInvitedPhone))
        {
            ErrorMessage = $"{code} {NewInvitedPhone} is already in your invite list.";
            return;
        }

        InvitedFriends.Add(new InvitedFriendItem($"{code} {NewInvitedPhone}", true, null, code, NewInvitedPhone));
        NewInvitedPhone = string.Empty;
    }

    private void RemoveInvite(InvitedFriendItem? item)
    {
        if (item is not null)
        {
            InvitedFriends.Remove(item);
        }
    }

    private Task CreateGroupAsync() => RunBusyAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(GroupName))
        {
            ErrorMessage = "Group name is required.";
            return;
        }

        var usernames = InvitedFriends.Where(i => !i.IsPhone && i.Username is not null).Select(i => i.Username!).ToList();
        var phones = InvitedFriends.Where(i => i.IsPhone).Select(i => new PhoneInviteRequest(i.PhoneCountryCode!, i.PhoneNumber!)).ToList();

        var created = await _apiClient.CreateGroupAsync(new CreateGroupRequest(
            GroupName.Trim(),
            SelectedCurrency,
            usernames,
            phones.Count > 0 ? phones : null));

        await Shell.Current.GoToAsync($"../GroupDetailPage?groupId={created.GroupId}");
    });
}

