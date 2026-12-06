using System.Globalization;
using SplitBillApp.Models;

namespace SplitBillApp.ViewModels;

public sealed class ExpenseParticipantItemViewModel : BaseViewModel
{
    private readonly Action _onInputChanged;
    private bool _isIncluded;
    private decimal _previewAmount;
    private string _exactAmountText = "0.00";

    public Guid AccountId { get; }
    public string DisplayName { get; }
    public bool IsCurrentUser { get; }
    public CurrencyCode Currency { get; }
    public AccountStatus Status { get; }
    public bool IsFrozen => Status == AccountStatus.Frozen;

    public bool IsIncluded
    {
        get => _isIncluded;
        set
        {
            if (SetProperty(ref _isIncluded, value))
            {
                _onInputChanged();
            }
        }
    }

    public decimal PreviewAmount
    {
        get => _previewAmount;
        internal set
        {
            if (SetProperty(ref _previewAmount, value))
            {
                OnPropertyChanged(nameof(FormattedPreviewAmount));
            }
        }
    }

    public string FormattedPreviewAmount => $"{Currency} {PreviewAmount:F2}";

    public string ExactAmountText
    {
        get => _exactAmountText;
        set
        {
            if (SetProperty(ref _exactAmountText, value))
            {
                OnPropertyChanged(nameof(ParsedExactAmount));
                _onInputChanged();
            }
        }
    }

    public decimal ParsedExactAmount
        => decimal.TryParse(ExactAmountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0m;

    public ExpenseParticipantItemViewModel(MemberAccountDto member, Action onInputChanged)
    {
        ArgumentNullException.ThrowIfNull(member);
        ArgumentNullException.ThrowIfNull(onInputChanged);

        AccountId = member.AccountId;
        DisplayName = member.DisplayName;
        IsCurrentUser = member.IsCurrentUser;
        Currency = member.Currency;
        Status = member.Status;
        _isIncluded = member.Status == AccountStatus.Active;
        _onInputChanged = onInputChanged;
    }
}
