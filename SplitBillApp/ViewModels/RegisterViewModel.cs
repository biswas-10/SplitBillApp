using System.Text.RegularExpressions;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed record CountryDialCodeOption(string Label, string Code)
{
    public override string ToString() => Label;
}

public sealed partial class RegisterViewModel : BaseViewModel
{
    [GeneratedRegex("^[a-z0-9._]{3,24}$")]
    private static partial Regex UsernameFormatRegex();

    private readonly IAuthApiClient _authApiClient;
    private readonly IAuthSessionService _authSession;

    private CancellationTokenSource? _checkCts;
    private string _displayName = string.Empty;
    private string _username = string.Empty;
    private string _password = string.Empty;
    private CountryDialCodeOption _selectedCountryCode;
    private string _phoneNumber = string.Empty;

    private string _availabilityText = "Enter 3-24 chars (a-z, 0-9, ., _)";
    private Color _availabilityColor = Color.FromArgb("#64748B");
    private bool _isUsernameAvailable;

    private string _strengthLabel = "Min 6 characters";
    private Color _strengthColor = Color.FromArgb("#64748B");
    private string _strengthHint = "Tip: mix uppercase, numbers, and symbols.";

        public IReadOnlyList<CountryDialCodeOption> CountryCodeOptions { get; } =
[
    new("US (+1)", "+1"),
    new("Canada (+1)", "+1"),
    new("India (+91)", "+91"),
    new("Nepal (+977)", "+977")
];

    public string DisplayName
    {
        get => _displayName;
        set => SetProperty(ref _displayName, value);
    }

    public string Username
    {
        get => _username;
        set
        {
            if (SetProperty(ref _username, value))
            {
                _ = DebouncedCheckUsernameAsync(value);
            }
        }
    }

    public string Password
    {
        get => _password;
        set
        {
            if (SetProperty(ref _password, value))
            {
                EvaluateStrength(value);
            }
        }
    }

    public CountryDialCodeOption SelectedCountryCode
    {
        get => _selectedCountryCode;
        set => SetProperty(ref _selectedCountryCode, value);
    }

    public string PhoneNumber
    {
        get => _phoneNumber;
        set
        {
            var digitsOnly = new string((value ?? string.Empty).Where(char.IsDigit).Take(10).ToArray());
            SetProperty(ref _phoneNumber, digitsOnly);
        }
    }

    public string AvailabilityText
    {
        get => _availabilityText;
        private set => SetProperty(ref _availabilityText, value);
    }

    public Color AvailabilityColor
    {
        get => _availabilityColor;
        private set => SetProperty(ref _availabilityColor, value);
    }

    public bool IsUsernameAvailable
    {
        get => _isUsernameAvailable;
        private set => SetProperty(ref _isUsernameAvailable, value);
    }

    public string StrengthLabel
    {
        get => _strengthLabel;
        private set => SetProperty(ref _strengthLabel, value);
    }

    public Color StrengthColor
    {
        get => _strengthColor;
        private set => SetProperty(ref _strengthColor, value);
    }

    public string StrengthHint
    {
        get => _strengthHint;
        private set => SetProperty(ref _strengthHint, value);
    }

    public Func<string, Task>? OnRegisteredNavigateToLoginAsync { get; set; }

    public ICommand RegisterCommand { get; }

    public RegisterViewModel(IAuthApiClient authApiClient, IAuthSessionService authSession)
    {
        _authApiClient = authApiClient;
        _authSession = authSession;
        Title = "Create Account";
        _selectedCountryCode = CountryCodeOptions[0];

        RegisterCommand = new AsyncCommand(RegisterAsync);
    }

    private async Task DebouncedCheckUsernameAsync(string raw)
    {
        _checkCts?.Cancel();
        _checkCts?.Dispose();
        _checkCts = new CancellationTokenSource();
        var ct = _checkCts.Token;

        var candidate = raw?.Trim().TrimStart('@').ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(candidate))
        {
            IsUsernameAvailable = false;
            AvailabilityText = "Enter 3-24 chars (a-z, 0-9, ., _)";
            AvailabilityColor = Color.FromArgb("#64748B");
            return;
        }

        if (!UsernameFormatRegex().IsMatch(candidate))
        {
            IsUsernameAvailable = false;
            AvailabilityText = "Invalid format (3-24 chars: a-z, 0-9, ., _)";
            AvailabilityColor = Color.FromArgb("#B45309");
            return;
        }

        AvailabilityText = $"Checking @{candidate}...";
        AvailabilityColor = Color.FromArgb("#64748B");

        try
        {
            await Task.Delay(350, ct);
            var res = await _authApiClient.CheckUsernameAsync(candidate, ct);
            if (ct.IsCancellationRequested) return;

            IsUsernameAvailable = res.Available;
            if (res.Available)
            {
                AvailabilityText = $"Available (@{res.Username})";
                AvailabilityColor = Color.FromArgb("#15803D");
            }
            else
            {
                AvailabilityText = "Taken";
                AvailabilityColor = Color.FromArgb("#B91C1C");
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
            AvailabilityText = "Unable to check availability right now.";
            AvailabilityColor = Color.FromArgb("#64748B");
        }
    }

    private void EvaluateStrength(string? password)
    {
        var pwd = password ?? string.Empty;
        if (pwd.Length < 6)
        {
            StrengthLabel = pwd.Length == 0 ? "Min 6 characters" : "Weak (min 6 characters)";
            StrengthColor = pwd.Length == 0 ? Color.FromArgb("#64748B") : Color.FromArgb("#DC2626");
            StrengthHint = "Password must be at least 6 characters.";
            return;
        }

        var score = (pwd.Any(char.IsUpper) ? 1 : 0)
            + (pwd.Any(char.IsLower) ? 1 : 0)
            + (pwd.Any(char.IsDigit) ? 1 : 0)
            + (pwd.Any(c => !char.IsLetterOrDigit(c)) ? 1 : 0);

        if ((pwd.Length >= 10 && score >= 3) || (pwd.Length >= 8 && score == 4))
        {
            StrengthLabel = "Strong";
            StrengthColor = Color.FromArgb("#469430");
            StrengthHint = "Great password strength!";
        }
        else if (score >= 2 && pwd.Length >= 7)
        {
            StrengthLabel = "Normal";
            StrengthColor = Color.FromArgb("#D97706");
            StrengthHint = "Tip: add uppercase, numbers, or symbols for Strong.";
        }
        else
        {
            StrengthLabel = "Weak";
            StrengthColor = Color.FromArgb("#DC2626");
            StrengthHint = "Tip: add uppercase letters, numbers, and symbols.";
        }
    }

    private Task RegisterAsync() => RunBusyAsync(async () =>
    {
        var normalizedUsername = Username.Trim().TrimStart('@').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            ErrorMessage = "Username is required.";
            return;
        }

        if (string.IsNullOrEmpty(Password) || Password.Length < 6)
        {
            ErrorMessage = "Password must be at least 6 characters long.";
            return;
        }

        string? countryCode = null;
        string? phone = null;
        if (!string.IsNullOrWhiteSpace(PhoneNumber))
        {
            if (PhoneNumber.Length != 10)
            {
                ErrorMessage = "Optional phone number must be exactly 10 digits (or leave it blank).";
                return;
            }

            countryCode = SelectedCountryCode.Code;
            phone = PhoneNumber;
        }

        var display = string.IsNullOrWhiteSpace(DisplayName) ? normalizedUsername : DisplayName.Trim();

        var created = await _authApiClient.RegisterAsync(new RegisterRequest(
            normalizedUsername,
            display,
            Password,
            countryCode,
            phone));

        // Save per-user credentials for this user ONLY and redirect to LoginPage (no auto-login bypass)
        await _authSession.SaveRegisteredCredentialsAsync(created.Username, Password);

        if (OnRegisteredNavigateToLoginAsync is not null)
        {
            await OnRegisteredNavigateToLoginAsync(created.Username);
        }
    });
}
