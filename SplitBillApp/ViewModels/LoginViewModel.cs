using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed class LoginViewModel : BaseViewModel
{
    private readonly IAuthApiClient _authApiClient;
    private readonly IAuthSessionService _authSession;

    private string _username = string.Empty;
    private string _password = string.Empty;
    private SavedUserCredentials? _scopedSavedCredentials;
    private string? _statusBanner;

    public string Username
    {
        get => _username;
        set
        {
            if (SetProperty(ref _username, value))
            {
                _ = LoadScopedCredentialsAsync(value);
            }
        }
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool HasScopedSavedCredentials => _scopedSavedCredentials is not null;
    public string SavedUsername => _scopedSavedCredentials?.Username ?? string.Empty;
    public string SavedPassword => _scopedSavedCredentials?.Password ?? string.Empty;

    public string? StatusBanner
    {
        get => _statusBanner;
        set
        {
            if (SetProperty(ref _statusBanner, value))
            {
                OnPropertyChanged(nameof(HasStatusBanner));
            }
        }
    }

    public bool HasStatusBanner => !string.IsNullOrWhiteSpace(StatusBanner);

    public ICommand LoginCommand { get; }
    public ICommand CopySavedUsernameCommand { get; }
    public ICommand CopySavedPasswordCommand { get; }
    public ICommand FillSavedCredentialsCommand { get; }

    public LoginViewModel(IAuthApiClient authApiClient, IAuthSessionService authSession)
    {
        _authApiClient = authApiClient;
        _authSession = authSession;
        Title = "Login";

        LoginCommand = new AsyncCommand(LoginAsync);
        CopySavedUsernameCommand = new AsyncCommand(CopyUsernameAsync);
        CopySavedPasswordCommand = new AsyncCommand(CopyPasswordAsync);
        FillSavedCredentialsCommand = new Command(FillSavedCredentials);
    }

    public async Task InitializeAsync(string? preselectedUsername = null, string? confirmationBanner = null)
    {
        ClearError();
        StatusBanner = confirmationBanner;

        var targetUser = !string.IsNullOrWhiteSpace(preselectedUsername)
            ? preselectedUsername
            : _authSession.LastSelectedUsername;

        if (!string.IsNullOrWhiteSpace(targetUser))
        {
            Username = targetUser;
            await LoadScopedCredentialsAsync(targetUser);
        }
        else
        {
            await LoadScopedCredentialsAsync(Username);
        }
    }

    // LEARN: Strictly loads saved credentials ONLY for the typed/selected username.
    // User A never sees User B's saved password, and User B never sees User A's.
    private async Task LoadScopedCredentialsAsync(string? typedUsername)
    {
        var creds = await _authSession.GetSavedCredentialsForUserAsync(typedUsername);
        _scopedSavedCredentials = creds;
        OnPropertyChanged(nameof(HasScopedSavedCredentials));
        OnPropertyChanged(nameof(SavedUsername));
        OnPropertyChanged(nameof(SavedPassword));
    }

    private async Task CopyUsernameAsync()
    {
        if (!string.IsNullOrWhiteSpace(SavedUsername))
        {
            await Clipboard.Default.SetTextAsync(SavedUsername);
            StatusBanner = $"Copied username '{SavedUsername}'.";
        }
    }

    private async Task CopyPasswordAsync()
    {
        if (!string.IsNullOrWhiteSpace(SavedPassword))
        {
            await Clipboard.Default.SetTextAsync(SavedPassword);
            StatusBanner = "Copied saved password.";
        }
    }

    private void FillSavedCredentials()
    {
        if (_scopedSavedCredentials is null) return;
        Username = _scopedSavedCredentials.Username;
        Password = _scopedSavedCredentials.Password;
    }

    private Task LoginAsync() => RunBusyAsync(async () =>
    {
        StatusBanner = null;
        var cleanUser = Username.Trim().TrimStart('@').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(cleanUser) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Enter both username and password.";
            return;
        }

        var auth = await _authApiClient.LoginAsync(new LoginRequest(cleanUser, Password));
        await _authSession.SaveLoginSessionAsync(auth, Password);

        if (Application.Current is App app)
        {
            app.SwitchToMainAppShell();
        }
    });
}
