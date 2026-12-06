using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;
using System.Collections.ObjectModel;
using System.Globalization;

namespace SplitBillApp.ViewModels;

public partial class AddExpenseViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ISplitLedgerApiService _apiService;
    private Guid _groupId;
    private Guid _pendingIdempotencyKey = Guid.NewGuid();

    public ObservableCollection<MemberAccountDto> Members { get; } = [];
    public ObservableCollection<ExpenseParticipantItemViewModel> Participants { get; } = [];

    [ObservableProperty]
    private string _groupName = string.Empty;

    [ObservableProperty]
    private string _currency = "NPR";

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _totalAmountText = string.Empty;

    [ObservableProperty]
    private MemberAccountDto? _selectedPayer;

    [ObservableProperty]
    private bool _isEqualSplit = true;

    [ObservableProperty]
    private bool _isExactSplit;

    [ObservableProperty]
    private string _allocationSummaryText = "Enter an amount to preview deterministic shares.";

    [ObservableProperty]
    private bool _isAllocationBalanced = true;

    [ObservableProperty]
    private bool _canSubmit;

    [ObservableProperty]
    private string _idempotencyKeyPreview = string.Empty;

    public AddExpenseViewModel(ISplitLedgerApiService apiService)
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
    public async Task LoadMembersAsync()
    {
        if (_groupId == Guid.Empty || IsBusy) return;

        try
        {
            IsBusy = true;
            DismissError();

            var detail = await _apiService.GetGroupDetailAsync(_groupId);
            GroupName = detail.Name;
            Currency = detail.Currency;

            Members.Clear();
            Participants.Clear();

            foreach (var member in detail.Members)
            {
                Members.Add(member);
                Participants.Add(new ExpenseParticipantItemViewModel(member, detail.Currency, RecalculateShares));
            }

            SelectedPayer = Members.FirstOrDefault(m => m.IsCurrentUser) ?? Members.FirstOrDefault();
            RecalculateShares();
        }
        catch (ApiProblemException ex)
        {
            SetProblemError(ex);
        }
        catch (Exception ex)
        {
            SetGenericError("Unable to Load Members", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SelectSplitMode(string mode)
    {
        IsEqualSplit = mode == "Equal";
        IsExactSplit = mode == "Exact";

        foreach (var p in Participants)
        {
            p.IsExactMode = IsExactSplit;
            if (IsExactSplit && p.IsSelected && string.IsNullOrWhiteSpace(p.ExactAmountText) && p.CalculatedShare > 0)
            {
                p.ExactAmountText = p.CalculatedShare.ToString("0.00", CultureInfo.InvariantCulture);
            }
        }

        RecalculateShares();
    }

    [RelayCommand]
    private async Task SubmitExpenseAsync()
    {
        if (IsBusy || !CanSubmit || SelectedPayer is null) return;

        if (!TryParseAmount(TotalAmountText, out var totalAmount) || totalAmount <= 0m)
        {
            SetGenericError("Invalid Amount", "Please enter a positive expense total.");
            return;
        }

        var allocations = Participants
            .Where(p => p.IsSelected && p.CalculatedShare > 0m)
            .Select(p => new ExpenseSplitAllocationRequest(p.AccountId, p.CalculatedShare))
            .ToList();

        if (allocations.Count == 0)
        {
            SetGenericError("No Participants", "Select at least one participating member.");
            return;
        }

        try
        {
            IsBusy = true;
            DismissError();

            var request = new CreateExpenseRequest(
                _groupId,
                Title.Trim(),
                totalAmount,
                SelectedPayer.AccountId,
                IsEqualSplit ? SplitMode.Equal : SplitMode.Exact,
                allocations);

            await _apiService.CreateExpenseAsync(request, _pendingIdempotencyKey);

            // Reset key only after confirmed posting so retries reuse the same key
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
            SetGenericError("Expense Posting Failed", ex.Message);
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

    partial void OnTitleChanged(string value)
    {
        ResetIdempotencyKeyOnEdit();
        UpdateCanSubmit();
    }

    partial void OnTotalAmountTextChanged(string value)
    {
        ResetIdempotencyKeyOnEdit();
        RecalculateShares();
    }

    partial void OnSelectedPayerChanged(MemberAccountDto? value)
    {
        ResetIdempotencyKeyOnEdit();
        UpdateCanSubmit();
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

    private void RecalculateShares()
    {
        if (!TryParseAmount(TotalAmountText, out var totalAmount) || totalAmount <= 0m)
        {
            foreach (var p in Participants)
                p.CalculatedShare = 0m;

            AllocationSummaryText = $"Enter a positive total in {Currency} to preview split legs.";
            IsAllocationBalanced = true;
            UpdateCanSubmit();
            return;
        }

        totalAmount = Math.Round(totalAmount, 2, MidpointRounding.AwayFromZero);
        var activeParticipants = Participants.Where(p => p.IsSelected).ToList();

        if (activeParticipants.Count == 0)
        {
            foreach (var p in Participants)
                p.CalculatedShare = 0m;

            AllocationSummaryText = "Select at least 1 participating member.";
            IsAllocationBalanced = false;
            UpdateCanSubmit();
            return;
        }

        if (IsEqualSplit)
        {
            // Deterministic minor-unit (cent/paisa) remainder allocation
            long totalMinor = (long)Math.Round(totalAmount * 100m, MidpointRounding.AwayFromZero);
            int count = activeParticipants.Count;
            long baseMinor = totalMinor / count;
            long remainder = totalMinor % count;

            for (int i = 0; i < count; i++)
            {
                long shareMinor = baseMinor + (i < remainder ? 1 : 0);
                activeParticipants[i].CalculatedShare = shareMinor / 100m;
            }

            foreach (var p in Participants.Where(p => !p.IsSelected))
                p.CalculatedShare = 0m;

            IsAllocationBalanced = true;
            AllocationSummaryText = remainder == 0
                ? $"Exact equal split · {count} × {Currency} {baseMinor / 100m:N2} = {Currency} {totalAmount:N2}"
                : $"Deterministic remainder applied (+0.01 to first {remainder}) · Total = {Currency} {totalAmount:N2}";
        }
        else
        {
            decimal allocated = 0m;
            foreach (var p in Participants)
            {
                if (!p.IsSelected)
                {
                    p.CalculatedShare = 0m;
                    continue;
                }

                var parsed = TryParseAmount(p.ExactAmountText, out var exact) ? Math.Round(exact, 2, MidpointRounding.AwayFromZero) : 0m;
                p.CalculatedShare = Math.Max(0m, parsed);
                allocated += p.CalculatedShare;
            }

            decimal delta = totalAmount - allocated;
            IsAllocationBalanced = Math.Abs(delta) <= 0.001m;

            AllocationSummaryText = delta switch
            {
                > 0.001m => $"Remaining to allocate: {Currency} {delta:N2} (Allocated {Currency} {allocated:N2} / {Currency} {totalAmount:N2})",
                < -0.001m => $"Over-allocated by {Currency} {Math.Abs(delta):N2} (Allocated {Currency} {allocated:N2} / {Currency} {totalAmount:N2})",
                _ => $"Exact split balanced · {Currency} {allocated:N2} = {Currency} {totalAmount:N2}"
            };
        }

        UpdateCanSubmit();
    }

    private void UpdateCanSubmit()
    {
        bool validAmount = TryParseAmount(TotalAmountText, out var total) && total > 0m;
        bool hasTitle = !string.IsNullOrWhiteSpace(Title);
        bool hasSelected = Participants.Any(p => p.IsSelected && p.CalculatedShare > 0m);

        CanSubmit = !IsBusy && hasTitle && validAmount && SelectedPayer is not null && hasSelected && IsAllocationBalanced;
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