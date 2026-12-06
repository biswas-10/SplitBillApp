using CommunityToolkit.Mvvm.ComponentModel;
using SplitBillApp.Models;

namespace SplitBillApp.ViewModels;

public partial class ExpenseParticipantItemViewModel : ObservableObject
{
    private readonly Action _onChanged;

    public Guid AccountId { get; }
    public string DisplayName { get; }
    public AccountStatus Status { get; }
    public string Currency { get; }
    public string StatusLabel => Status == AccountStatus.Frozen ? "Frozen" : "Active";

    [ObservableProperty]
    private bool _isSelected = true;

    [ObservableProperty]
    private bool _isExactMode;

    [ObservableProperty]
    private string _exactAmountText = string.Empty;

    [ObservableProperty]
    private decimal _calculatedShare;

    public string CalculatedShareDisplay => IsSelected
        ? $"{Currency} {CalculatedShare:N2}"
        : $"{Currency} 0.00";

    public ExpenseParticipantItemViewModel(
        MemberAccountDto member,
        string currency,
        Action onChanged)
    {
        AccountId = member.AccountId;
        DisplayName = member.DisplayName;
        Status = member.Status;
        Currency = currency;
        _onChanged = onChanged;
    }

    partial void OnIsSelectedChanged(bool value)
    {
        if (!value)
            CalculatedShare = 0m;

        OnPropertyChanged(nameof(CalculatedShareDisplay));
        _onChanged();
    }

    partial void OnExactAmountTextChanged(string value)
    {
        if (IsExactMode)
            _onChanged();
    }

    partial void OnCalculatedShareChanged(decimal value)
    {
        OnPropertyChanged(nameof(CalculatedShareDisplay));
    }
}