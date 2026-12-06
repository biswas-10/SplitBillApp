using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed class AddExpenseViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ISplitBillApiClient _apiClient;

    // LEARN: Idempotency-Key Lifecycle:
    // 1. Created lazily on first Submit attempt for this form state.
    // 2. Preserved if Submit fails (network drop/timeout) so Retry sends the EXACT same key.
    // 3. Rotated (cleared to null) ONLY after a successful post OR when the user edits any form input.
    private string? _pendingIdempotencyKey;

    private Guid _groupId;
    private string _expenseTitle = string.Empty;
    private string _totalAmountText = string.Empty;
    private CurrencyCode _currency = CurrencyCode.NPR;
    private MemberAccountDto? _paidByAccount;
    private SplitMode _selectedSplitMode = SplitMode.Equal;
    private decimal _exactAllocatedTotal;
    private decimal _exactRemaining;

    public ObservableCollection<MemberAccountDto> Members { get; } = [];
    public ObservableCollection<ExpenseParticipantItemViewModel> Participants { get; } = [];
    public IReadOnlyList<SplitMode> AvailableSplitModes { get; } = [SplitMode.Equal, SplitMode.Exact];

    public Guid GroupId
    {
        get => _groupId;
        private set => SetProperty(ref _groupId, value);
    }

    public string ExpenseTitle
    {
        get => _expenseTitle;
        set
        {
            if (SetProperty(ref _expenseTitle, value))
            {
                InvalidatePendingIdempotencyKey();
            }
        }
    }

    public string TotalAmountText
    {
        get => _totalAmountText;
        set
        {
            if (SetProperty(ref _totalAmountText, value))
            {
                InvalidatePendingIdempotencyKey();
                RecalculatePreview();
            }
        }
    }

    public CurrencyCode Currency
    {
        get => _currency;
        private set => SetProperty(ref _currency, value);
    }

    public MemberAccountDto? PaidByAccount
    {
        get => _paidByAccount;
        set
        {
            if (SetProperty(ref _paidByAccount, value))
            {
                InvalidatePendingIdempotencyKey();
            }
        }
    }

    public SplitMode SelectedSplitMode
    {
        get => _selectedSplitMode;
        set
        {
            if (SetProperty(ref _selectedSplitMode, value))
            {
                OnPropertyChanged(nameof(IsEqualMode));
                OnPropertyChanged(nameof(IsExactMode));
                InvalidatePendingIdempotencyKey();
                RecalculatePreview();
            }
        }
    }

    public bool IsEqualMode => SelectedSplitMode == SplitMode.Equal;
    public bool IsExactMode => SelectedSplitMode == SplitMode.Exact;

    public decimal ExactAllocatedTotal
    {
        get => _exactAllocatedTotal;
        private set => SetProperty(ref _exactAllocatedTotal, value);
    }

    public decimal ExactRemaining
    {
        get => _exactRemaining;
        private set => SetProperty(ref _exactRemaining, value);
    }

    public ICommand LoadCommand { get; }
    public ICommand SubmitExpenseCommand { get; }
    public ICommand CancelCommand { get; }

    public AddExpenseViewModel(ISplitBillApiClient apiClient)
    {
        _apiClient = apiClient;
        Title = "Add Expense";

        LoadCommand = new AsyncCommand(LoadGroupAsync);
        SubmitExpenseCommand = new AsyncCommand(SubmitExpenseAsync);
        CancelCommand = new AsyncCommand(() => Shell.Current.GoToAsync(".."));
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("groupId", out var raw) && Guid.TryParse(raw?.ToString(), out var parsed))
        {
            GroupId = parsed;
            _ = LoadGroupAsync();
        }
    }

    public Task LoadGroupAsync()
    {
        if (GroupId == Guid.Empty)
        {
            return Task.CompletedTask;
        }

        return RunBusyAsync(async () =>
        {
            var detail = await _apiClient.GetGroupDetailAsync(GroupId);
            Currency = detail.Currency;

            Members.Clear();
            Participants.Clear();

            foreach (var member in detail.Members)
            {
                Members.Add(member);
                Participants.Add(new ExpenseParticipantItemViewModel(member, OnParticipantInputChanged));
            }

            PaidByAccount = Members.FirstOrDefault(m => m.IsCurrentUser) ?? Members.FirstOrDefault();
            InvalidatePendingIdempotencyKey();
            RecalculatePreview();
        });
    }

    private void OnParticipantInputChanged()
    {
        InvalidatePendingIdempotencyKey();
        RecalculatePreview();
    }

    private void InvalidatePendingIdempotencyKey() => _pendingIdempotencyKey = null;

    private void RecalculatePreview()
    {
        var total = ParseTotalAmount();

        if (SelectedSplitMode == SplitMode.Equal)
        {
            // LEARN: MUST match SplitCalculator.CalculateEqualAllocations on the backend 1:1!
            // Sort included participants by AccountId ascending and split integer minor units
            // with MidpointRounding.AwayFromZero so +0.01 remainder lands on the exact same person.
            var includedOrdered = Participants
                .Where(p => p.IsIncluded)
                .OrderBy(p => p.AccountId)
                .ToArray();

            foreach (var p in Participants)
            {
                p.PreviewAmount = 0.00m;
            }

            if (includedOrdered.Length > 0 && total > 0m)
            {
                var totalMinor = (long)decimal.Round(total * 100m, 0, MidpointRounding.AwayFromZero);
                var count = includedOrdered.Length;
                var baseMinor = totalMinor / count;
                var remainder = totalMinor % count;

                for (var i = 0; i < count; i++)
                {
                    var shareMinor = baseMinor + (i < remainder ? 1L : 0L);
                    includedOrdered[i].PreviewAmount = shareMinor / 100m;
                }
            }

            ExactAllocatedTotal = total;
            ExactRemaining = 0m;
        }
        else
        {
            var allocated = Participants
                .Where(p => p.IsIncluded)
                .Sum(p => p.ParsedExactAmount);

            foreach (var p in Participants)
            {
                p.PreviewAmount = p.IsIncluded ? p.ParsedExactAmount : 0m;
            }

            ExactAllocatedTotal = allocated;
            ExactRemaining = total - allocated;
        }
    }

    private decimal ParseTotalAmount()
    {
        if (decimal.TryParse(TotalAmountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var inv))
        {
            return inv;
        }

        return decimal.TryParse(TotalAmountText, NumberStyles.Number, CultureInfo.CurrentCulture, out var cur)
            ? cur
            : 0m;
    }

    private async Task SubmitExpenseAsync()
    {
        if (PaidByAccount is null)
        {
            ErrorMessage = "Select who paid for this expense.";
            return;
        }

        var totalAmount = ParseTotalAmount();
        if (totalAmount <= 0m)
        {
            ErrorMessage = "Total amount must be greater than zero.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ExpenseTitle))
        {
            ErrorMessage = "Expense title is required.";
            return;
        }

        var included = Participants.Where(p => p.IsIncluded).ToList();
        if (included.Count == 0)
        {
            ErrorMessage = "Select at least one participant to split with.";
            return;
        }

        List<ExpenseSplitAllocationRequest> allocations;
        if (SelectedSplitMode == SplitMode.Equal)
        {
            // Send canonical AccountId order alongside preview amounts; server remains authoritative.
            allocations = included
                .OrderBy(p => p.AccountId)
                .Select(p => new ExpenseSplitAllocationRequest(p.AccountId, p.PreviewAmount))
                .ToList();
        }
        else
        {
            allocations = included
                .Select(p => new ExpenseSplitAllocationRequest(p.AccountId, p.ParsedExactAmount))
                .ToList();
        }

        var request = new CreateExpenseRequest(
            GroupId,
            ExpenseTitle.Trim(),
            totalAmount,
            PaidByAccount.AccountId,
            SelectedSplitMode,
            allocations);

        // Generate key once per attempt session; keep it if the network call fails!
        _pendingIdempotencyKey ??= Guid.NewGuid().ToString("N");

        var succeeded = await RunBusyAsync(async () =>
        {
            await _apiClient.PostExpenseAsync(GroupId, request, _pendingIdempotencyKey);
            _pendingIdempotencyKey = null;
            await Shell.Current.GoToAsync("..");
        });

        if (succeeded)
        {
            _pendingIdempotencyKey = null;
        }
    }
}
