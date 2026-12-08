using SplitBillApp.Services;

namespace SplitBillApp.Pages;

public partial class MinimalCollabPage : ContentPage
{
    private sealed record CountryOption(string Label, string Code);

    private static readonly List<CountryOption> CountryOptions =
    [
        new("US (+1)", "+1"),
        new("Canada (+1)", "+1"),
        new("India (+91)", "+91"),
        new("Nepal (+977)", "+977")
    ];

    private readonly MinimalCollabAuthService _authService = new();
    private bool _isRegisterMode;

    public MinimalCollabPage()
    {
        InitializeComponent();
        SetupCountryPickers();
        SetAuthMode(isRegister: false);
    }

    private void SetupCountryPickers()
    {
        var labels = CountryOptions.Select(c => c.Label).ToList();

        RegisterCountryPicker.ItemsSource = labels;
        RegisterCountryPicker.SelectedIndex = 0;

        InviteCountryPicker.ItemsSource = labels;
        InviteCountryPicker.SelectedIndex = 0;
    }

    private string? GetSelectedCountryCode(Picker picker)
    {
        if (picker.SelectedIndex < 0 || picker.SelectedIndex >= CountryOptions.Count)
            return null;

        return CountryOptions[picker.SelectedIndex].Code;
    }

    private void SetAuthMode(bool isRegister)
    {
        _isRegisterMode = isRegister;
        LoginFormSection.IsVisible = !isRegister;
        RegisterFormSection.IsVisible = isRegister;

        if (!isRegister)
        {
            RegisterUsernameAvailabilityLabel.Text = string.Empty;
        }
    }

    private void OnChooseLoginClicked(object? sender, EventArgs e)
    {
        SetAuthMode(isRegister: false);
        StatusBannerLabel.Text = "Login mode selected.";
    }

    private void OnChooseRegisterClicked(object? sender, EventArgs e)
    {
        SetAuthMode(isRegister: true);
        StatusBannerLabel.Text = "Register mode selected.";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshScreenStateAsync();
    }

    private async Task RefreshScreenStateAsync()
    {
        var activeUser = await _authService.GetActiveUsernameAsync();
        if (!string.IsNullOrWhiteSpace(activeUser))
        {
            AuthSection.IsVisible = false;
            LoggedInSection.IsVisible = true;
            ActiveUserLabel.Text = $"Active Session: @{activeUser} (stays active until Log Out)";
            StatusBannerLabel.Text = $"Signed in as @{activeUser}";
            await LoadInvitesAndFriendsAsync();
        }
        else
        {
            AuthSection.IsVisible = true;
            LoggedInSection.IsVisible = false;
            StatusBannerLabel.Text = "Logged out — choose Login or Register, or use a saved account below.";
            await RenderSavedAccountsAsync();
        }
    }

    private void OnDigitsOnlyTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not Entry entry) return;
        var digitsOnly = MinimalCollabAuthService.NormalizePhone10(e.NewTextValue);
        if (digitsOnly.Length > 10)
            digitsOnly = digitsOnly[..10];

        if (entry.Text != digitsOnly)
            entry.Text = digitsOnly;
    }

    private async void OnRegisterUsernameTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (!_isRegisterMode) return;

        var candidate = (e.NewTextValue ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(candidate))
        {
            RegisterUsernameAvailabilityLabel.Text = "Enter a username to check availability";
            RegisterUsernameAvailabilityLabel.TextColor = Colors.Gray;
            return;
        }

        try
        {
            var res = await _authService.CheckUsernameAsync(candidate);
            if (res.Available)
            {
                RegisterUsernameAvailabilityLabel.Text = $"@{res.Username} is AVAILABLE";
                RegisterUsernameAvailabilityLabel.TextColor = Colors.Green;
            }
            else
            {
                RegisterUsernameAvailabilityLabel.Text = $"@{res.Username} is NOT available ({res.Reason ?? "already taken"})";
                RegisterUsernameAvailabilityLabel.TextColor = Colors.IndianRed;
            }
        }
        catch (Exception ex)
        {
            RegisterUsernameAvailabilityLabel.Text = $"Check failed: {ex.Message}";
            RegisterUsernameAvailabilityLabel.TextColor = Colors.OrangeRed;
        }
    }

    private async void OnSubmitRegisterClicked(object? sender, EventArgs e)
    {
        try
        {
            var result = await _authService.RegisterAsync(
                RegisterUsernameEntry.Text ?? string.Empty,
                RegisterPasswordEntry.Text ?? string.Empty,
                GetSelectedCountryCode(RegisterCountryPicker),
                RegisterPhoneEntry.Text ?? string.Empty);

            StatusBannerLabel.Text = result.Message;
            if (result.Ok) { RegisterPasswordEntry.Text = string.Empty; NavigateToMainApp(); }
        }
        catch (Exception ex)
        {
            StatusBannerLabel.Text = $"Register error: {ex.Message}";
        }
    }

    private async void OnSubmitLoginClicked(object? sender, EventArgs e)
    {
        try
        {
            var result = await _authService.LoginAsync(
                LoginUsernameEntry.Text ?? string.Empty,
                LoginPasswordEntry.Text ?? string.Empty);

            StatusBannerLabel.Text = result.Message;
            if (result.Ok) { LoginPasswordEntry.Text = string.Empty; NavigateToMainApp(); }
        }
        catch (Exception ex)
        {
            StatusBannerLabel.Text = $"Login error: {ex.Message}";
        }
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        await _authService.LogoutAsync();
        LoginPasswordEntry.Text = string.Empty;
        SetAuthMode(isRegister: false);
        await RefreshScreenStateAsync();
    }

    private async Task RenderSavedAccountsAsync()
    {
        SavedAccountsContainer.Children.Clear();
        var saved = await _authService.GetSavedCredentialsAsync();
        if (saved.Count == 0)
        {
            SavedAccountsContainer.Children.Add(new Label
            {
                Text = "No saved accounts yet on this device.",
                FontSize = 13
            });
            return;
        }

        foreach (var entry in saved)
        {
            var card = new Border
            {
                Padding = 12,
                StrokeThickness = 1
            };

            var stack = new VerticalStackLayout { Spacing = 6 };
            stack.Children.Add(new Label { Text = $"Username: {entry.Username}", FontAttributes = FontAttributes.Bold });
            stack.Children.Add(new Label { Text = $"Password: {entry.Password}" });
            if (!string.IsNullOrWhiteSpace(entry.PhoneNumber))
            {
                stack.Children.Add(new Label { Text = $"Phone: {entry.CountryCode} {entry.PhoneNumber}", FontSize = 12 });
            }

            var actions = new HorizontalStackLayout { Spacing = 8 };

            var copyUserBtn = new Button { Text = "Copy Username" };
            copyUserBtn.Clicked += async (_, _) =>
            {
                await Clipboard.Default.SetTextAsync(entry.Username);
                StatusBannerLabel.Text = $"Copied username '{entry.Username}'";
            };

            var copyPassBtn = new Button { Text = "Copy Password" };
            copyPassBtn.Clicked += async (_, _) =>
            {
                await Clipboard.Default.SetTextAsync(entry.Password);
                StatusBannerLabel.Text = $"Copied password for '{entry.Username}'";
            };

            var fillBtn = new Button { Text = "Fill Login" };
            fillBtn.Clicked += (_, _) =>
            {
                SetAuthMode(isRegister: false);
                LoginUsernameEntry.Text = entry.Username;
                LoginPasswordEntry.Text = entry.Password;
                StatusBannerLabel.Text = $"Filled login for '{entry.Username}'";
            };

            actions.Children.Add(copyUserBtn);
            actions.Children.Add(copyPassBtn);
            actions.Children.Add(fillBtn);
            stack.Children.Add(actions);

            card.Content = stack;
            SavedAccountsContainer.Children.Add(card);
        }
    }

    private async void OnSendInviteClicked(object? sender, EventArgs e)
    {
        try
        {
            var res = await _authService.InviteFriendByPhoneAsync(
                GetSelectedCountryCode(InviteCountryPicker),
                InvitePhoneEntry.Text ?? string.Empty,
                InviteUsernameFallbackEntry.Text ?? string.Empty);

            InviteResultLabel.Text = res.Message;
            if (res.Ok)
            {
                InvitePhoneEntry.Text = string.Empty;
                InviteUsernameFallbackEntry.Text = string.Empty;
                await LoadInvitesAndFriendsAsync();
            }
        }
        catch (Exception ex)
        {
            InviteResultLabel.Text = $"Error: {ex.Message}";
        }
    }

    private async void OnRefreshInvitesClicked(object? sender, EventArgs e)
    {
        await LoadInvitesAndFriendsAsync();
    }

    private async Task LoadInvitesAndFriendsAsync()
    {
        InvitesContainer.Children.Clear();
        try
        {
            var summary = await _authService.GetInvitesAndFriendsAsync();
            if (summary.Incoming.Count == 0)
            {
                InvitesContainer.Children.Add(new Label { Text = "No pending invites.", FontSize = 13 });
            }
            else
            {
                foreach (var invite in summary.Incoming)
                {
                    var row = new HorizontalStackLayout { Spacing = 8 };
                    row.Children.Add(new Label
                    {
                        Text = $"From @{invite.FromUsername}",
                        VerticalOptions = LayoutOptions.Center
                    });

                    var acceptBtn = new Button { Text = "Accept" };
                    acceptBtn.Clicked += async (_, _) =>
                    {
                        await _authService.RespondToInviteAsync(invite.Id, true);
                        await LoadInvitesAndFriendsAsync();
                    };

                    var declineBtn = new Button { Text = "Decline" };
                    declineBtn.Clicked += async (_, _) =>
                    {
                        await _authService.RespondToInviteAsync(invite.Id, false);
                        await LoadInvitesAndFriendsAsync();
                    };

                    row.Children.Add(acceptBtn);
                    row.Children.Add(declineBtn);
                    InvitesContainer.Children.Add(row);
                }
            }

            FriendsListLabel.Text = summary.Friends.Count == 0
                ? "Friends: none yet"
                : "Friends: " + string.Join(", ", summary.Friends.Select(f => $"@{f}"));
        }
        catch (Exception ex)
        {
            InvitesContainer.Children.Add(new Label { Text = $"Load error: {ex.Message}", FontSize = 13 });
        }
    }

    private void NavigateToMainApp()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AppShell();
        }
    }
}

