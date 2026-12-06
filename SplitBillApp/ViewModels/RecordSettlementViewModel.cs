using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public partial class RecordSettlementViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ISplitLedgerApiService _apiService;
    private Guid _groupId;
    private Guid _pendingIdempotencyKey = Guid.NewGuid();
    private IReadOnlyList<SuggestedSettlementDto> _suggestions = [];

    public ObservableCollection<MemberAccountDto> Members { get; } = [];

    [ObservableProperty]
    private string _groupName = string.Empty;

    [ObservableProperty]
    private string _currency = "NPR";

    [ObservableProperty]
    private MemberAccountDto? _selectedPayer;

    [ObservableProperty]
    private MemberAccountDto? _selectedPayee;

    [ObservableProperty]
    private string _amountText = string.Empty;

    [ObservableProperty]
    private decimal _suggestedFullOwedAmount;

    [ObservableProperty]
    private string _quickFillChipText = "Settle Full Owed Amount";

    [ObservableProperty]
    private bool _hasQuickFillAmount;

    [ObservableProperty]
    private string _creditPreviewAccount = "—";

    [ObservableProperty]
    private string _debitPreviewAccount = "—";

    [ObservableProperty]
    private string _creditPreviewAmount = "0.00";

    [ObservableProperty]
    private string _debitPreviewAmount = "0.00";

    [ObservableProperty]
    private string _zeroSumPreviewLabel = "Balanced double-entry proof · Δ = 0.00";

    [ObservableProperty]
    private bool _canSubmit;

    [ObservableProperty]
    private string _idempotencyKeyPreview = string.Empty;

    public RecordSettlementViewModel(ISplitLedgerApiService apiService)
    {
        _apiService = apiService;
        RefreshIdempotencyPreview();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("GroupId", out var raw) && raw is Guid id)
        {
            _groupId = id;
        }
    }

    [RelayCommand]
    public async Task LoadGroupDataAsync()
    {
        if (_groupId == Guid.Empty || IsBusy) return;

        try
        {
            IsBusy = true;
            DismissError();

            var detail = await _apiService.GetGroupDetailAsync(_groupId);
            GroupName = detail.Name;
            Currency = detail.Currency;
            _suggestions = detail.SuggestedSettlements;

            Members.Clear();
            foreach (var member in detail.Members)
                Members.Add(member);

            var topSuggestion = _suggestions.FirstOrDefault();
            if (topSuggestion is not null)
            {
                SelectedPayer = Members.FirstOrDefault(m => m.AccountId == topSuggestion.FromAccountId);
                SelectedPayee = Members.FirstOrDefault(m => m.AccountId == topSuggestion.ToAccountId);
            }
            else
            {
                SelectedPayer = Members.OrderBy(m => m.NetBalance).FirstOrDefault();
                SelectedPayee = Members.OrderByDescending(m => m.NetBalance).FirstOrDefault(m => m.AccountId != SelectedPayer?.AccountId);
            }

            UpdateSettlementPreview();
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Unable to Load Settlement Data", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ApplyFullOwedAmount()
    {
        if (SuggestedFullOwedAmount <= 0m) return;
        AmountText = SuggestedFullOwedAmount.ToString("0.00", CultureInfo.InvariantCulture);
    }

    [RelayCommand]
    private async Task SubmitSettlementAsync()
    {
        if (IsBusy || !CanSubmit || SelectedPayer is null || SelectedPayee is null) return;

        if (!TryParseAmount(AmountText, out var amount) || amount <= 0m)
        {
            SetGenericError("Invalid Amount", "Settlement amount must be greater than zero.");
            return;
        }

        try
        {
            IsBusy = true;
            DismissError();

            var request = new RecordSettlementRequest(
                _groupId,
                SelectedPayer.AccountId,
                SelectedPayee.AccountId,
                Math.Round(amount, 2, MidpointRounding.AwayFromZero));

            await _apiService.RecordSettlementAsync(request, _pendingIdempotencyKey);

            _pendingIdempotencyKey = Guid.NewGuid();
            RefreshIdempotencyPreview();

            await Shell.Current.GoToAsync("..");
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Settlement Failed", ex.Message);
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

    partial void OnSelectedPayerChanged(MemberAccountDto? value)
    {
        ResetIdempotencyKeyOnEdit();
        UpdateQuickFillAmount();
        UpdateSettlementPreview();
    }

    partial void OnSelectedPayeeChanged(MemberAccountDto? value)
    {
        ResetIdempotencyKeyOnEdit();
        UpdateQuickFillAmount();
        UpdateSettlementPreview();
    }

    partial void OnAmountTextChanged(string value)
    {
        ResetIdempotencyKeyOnEdit();
        UpdateSettlementPreview();
    }

    private void ResetIdempotencyKeyOnEdit()
    {
        _pendingIdempotencyKey = Guid.NewGuid();
        RefreshIdempotencyPreview();
    }

    private void RefreshIdempotencyPreview()
    {
        IdempotencyKeyPreview = $"Idempotency-Key: {_pendingIdempotencyKey:D}";
    }

    private void UpdateQuickFillAmount()
    {
        if (SelectedPayer is null || SelectedPayee is null || SelectedPayer.AccountId == SelectedPayee.AccountId)
        {
            SuggestedFullOwedAmount = 0m;
            HasQuickFillAmount = false;
            QuickFillChipText = "Settle Full Owed Amount";
            return;
        }

        var exactSuggestion = _suggestions.FirstOrDefault(s =>
            s.FromAccountId == SelectedPayer.AccountId && s.ToAccountId == SelectedPayee.AccountId);

        decimal amount = exactSuggestion?.Amount ?? 0m;
        if (amount <= 0m && SelectedPayer.NetBalance < 0m && SelectedPayee.NetBalance > 0m)
        {
            amount = Math.Round(Math.Min(Math.Abs(SelectedPayer.NetBalance), SelectedPayee.NetBalance), 2);
        }
        else if (amount <= 0m && SelectedPayer.NetBalance < 0m)
        {
            amount = Math.Round(Math.Abs(SelectedPayer.NetBalance), 2);
        }

        SuggestedFullOwedAmount = amount;
        HasQuickFillAmount = amount > 0m;
        QuickFillChipText = amount > 0m
            ? $"Settle Full Owed Amount ({Currency} {amount:N2})"
            : "Settle Full Owed Amount";
    }

    private void UpdateSettlementPreview()
    {
        CreditPreviewAccount = SelectedPayer?.DisplayName ?? "Select Payer";
        DebitPreviewAccount = SelectedPayee?.DisplayName ?? "Select Payee";

        bool validAmount = TryParseAmount(AmountText, out var amount) && amount > 0m;
        decimal rounded = validAmount ? Math.Round(amount, 2, MidpointRounding.AwayFromZero) : 0m;

        CreditPreviewAmount = $"+{Currency} {rounded:N2}";
        DebitPreviewAmount = $"-{Currency} {rounded:N2}";
        ZeroSumPreviewLabel = $"Balanced double-entry proof · CR {Currency} {rounded:N2} / DR {Currency} {rounded:N2} · Δ = 0.00";

        bool distinctMembers = SelectedPayer is not null
            && SelectedPayee is not null
            && SelectedPayer.AccountId != SelectedPayee.AccountId;

        CanSubmit = !IsBusy && distinctMembers && validAmount;
    }

    private static bool TryParseAmount(string? text, out decimal amount)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            amount = 0m;
            return false;
        }

        return decimal.TryParse(text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount)
            || decimal.TryParse(text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out amount);
    }
}