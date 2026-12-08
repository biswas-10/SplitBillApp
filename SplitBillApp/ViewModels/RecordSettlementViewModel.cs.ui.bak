using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using SplitBillApp.Models;
using SplitBillApp.Services;

namespace SplitBillApp.ViewModels;

public sealed class RecordSettlementViewModel : BaseViewModel, IQueryAttributable
{
    private readonly ISplitBillApiClient _apiClient;

    // Preserved across failed network retries; rotated on success or form edits.
    private string? _pendingIdempotencyKey;

    private Guid _groupId;
    private Guid? _initialFromId;
    private Guid? _initialToId;
    private string? _initialAmountText;

    private MemberAccountDto? _fromAccount;
    private MemberAccountDto? _toAccount;
    private string _amountText = string.Empty;
    private CurrencyCode _currency = CurrencyCode.NPR;

    public ObservableCollection<MemberAccountDto> Members { get; } = [];
    public ObservableCollection<SuggestedSettlementDisplayItem> SuggestedSettlements { get; } = [];

    public Guid GroupId
    {
        get => _groupId;
        private set => SetProperty(ref _groupId, value);
    }

    public CurrencyCode Currency
    {
        get => _currency;
        private set
        {
            if (SetProperty(ref _currency, value))
            {
                RaiseJournalPreviewChanged();
            }
        }
    }

    public MemberAccountDto? FromAccount
    {
        get => _fromAccount;
        set
        {
            if (SetProperty(ref _fromAccount, value))
            {
                InvalidatePendingIdempotencyKey();
                RaiseJournalPreviewChanged();
            }
        }
    }

    public MemberAccountDto? ToAccount
    {
        get => _toAccount;
        set
        {
            if (SetProperty(ref _toAccount, value))
            {
                InvalidatePendingIdempotencyKey();
                RaiseJournalPreviewChanged();
            }
        }
    }

    public string AmountText
    {
        get => _amountText;
        set
        {
            if (SetProperty(ref _amountText, value))
            {
                InvalidatePendingIdempotencyKey();
                RaiseJournalPreviewChanged();
            }
        }
    }

    // LEARN: Matches your MAUI Journal Preview Convention & SplitBill.Domain Settlement math:
    // Payer (FromAccount) gets CR (+Amount) moving debt toward 0.00.
    // Payee (ToAccount)   gets DR (-Amount) reducing receivable toward 0.00.
    public string PayerJournalPreview
    {
        get
        {
            var amt = ParseAmount();
            var name = FromAccount?.DisplayName ?? "Payer";
            return $"{name}: CR +{Currency} {amt:F2}";
        }
    }

    public string PayeeJournalPreview
    {
        get
        {
            var amt = ParseAmount();
            var name = ToAccount?.DisplayName ?? "Payee";
            return $"{name}: DR -{Currency} {amt:F2}";
        }
    }

    public ICommand LoadCommand { get; }
    public ICommand ApplySuggestedSettlementCommand { get; }
    public ICommand SubmitSettlementCommand { get; }
    public ICommand CancelCommand { get; }

    public RecordSettlementViewModel(ISplitBillApiClient apiClient)
    {
        _apiClient = apiClient;
        Title = "Record Settlement";

        LoadCommand = new AsyncCommand(LoadGroupAsync);
        ApplySuggestedSettlementCommand = new Command<SuggestedSettlementDisplayItem>(ApplySuggestedSettlement);
        SubmitSettlementCommand = new AsyncCommand(SubmitSettlementAsync);
        CancelCommand = new AsyncCommand(() => Shell.Current.GoToAsync(".."));
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("groupId", out var rawGroup) && Guid.TryParse(rawGroup?.ToString(), out var gid))
        {
            GroupId = gid;
        }

        if (query.TryGetValue("fromAccountId", out var rawFrom) && Guid.TryParse(rawFrom?.ToString(), out var fid))
        {
            _initialFromId = fid;
        }

        if (query.TryGetValue("toAccountId", out var rawTo) && Guid.TryParse(rawTo?.ToString(), out var tid))
        {
            _initialToId = tid;
        }

        if (query.TryGetValue("amount", out var rawAmt) && rawAmt is not null)
        {
            _initialAmountText = rawAmt.ToString();
        }

        if (GroupId != Guid.Empty)
        {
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

            var namesById = detail.Members.ToDictionary(m => m.AccountId, m => m.DisplayName);

            Members.Clear();
            foreach (var member in detail.Members)
            {
                Members.Add(member);
            }

            SuggestedSettlements.Clear();
            foreach (var s in detail.SuggestedSettlements)
            {
                var fromName = namesById.TryGetValue(s.FromAccountId, out var fn) ? fn : "?";
                var toName = namesById.TryGetValue(s.ToAccountId, out var tn) ? tn : "?";
                SuggestedSettlements.Add(new SuggestedSettlementDisplayItem(
                    s.FromAccountId, s.ToAccountId, fromName, toName, s.Amount, detail.Currency));
            }

            if (_initialFromId.HasValue)
            {
                FromAccount = Members.FirstOrDefault(m => m.AccountId == _initialFromId.Value);
            }
            else
            {
                FromAccount ??= Members.FirstOrDefault(m => m.NetBalance < 0m) ?? Members.FirstOrDefault();
            }

            if (_initialToId.HasValue)
            {
                ToAccount = Members.FirstOrDefault(m => m.AccountId == _initialToId.Value);
            }
            else
            {
                ToAccount ??= Members.FirstOrDefault(m => m.NetBalance > 0m)
                    ?? Members.FirstOrDefault(m => m.AccountId != FromAccount?.AccountId);
            }

            if (!string.IsNullOrWhiteSpace(_initialAmountText))
            {
                AmountText = _initialAmountText;
            }
            else if (string.IsNullOrWhiteSpace(AmountText) && SuggestedSettlements.Count > 0)
            {
                ApplySuggestedSettlement(SuggestedSettlements[0]);
            }

            InvalidatePendingIdempotencyKey();
        });
    }

    private void ApplySuggestedSettlement(SuggestedSettlementDisplayItem? suggestion)
    {
        if (suggestion is null)
        {
            return;
        }

        FromAccount = Members.FirstOrDefault(m => m.AccountId == suggestion.FromAccountId);
        ToAccount = Members.FirstOrDefault(m => m.AccountId == suggestion.ToAccountId);
        AmountText = suggestion.Amount.ToString("F2", CultureInfo.InvariantCulture);
    }

    private void InvalidatePendingIdempotencyKey() => _pendingIdempotencyKey = null;

    private void RaiseJournalPreviewChanged()
    {
        OnPropertyChanged(nameof(PayerJournalPreview));
        OnPropertyChanged(nameof(PayeeJournalPreview));
    }

    private decimal ParseAmount()
    {
        if (decimal.TryParse(AmountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var inv))
        {
            return inv;
        }

        return decimal.TryParse(AmountText, NumberStyles.Number, CultureInfo.CurrentCulture, out var cur)
            ? cur
            : 0m;
    }

    private async Task SubmitSettlementAsync()
    {
        if (FromAccount is null || ToAccount is null)
        {
            ErrorMessage = "Select both a payer and a payee.";
            return;
        }

        if (FromAccount.AccountId == ToAccount.AccountId)
        {
            ErrorMessage = "Payer and payee must be two different accounts.";
            return;
        }

        var amount = ParseAmount();
        if (amount <= 0m)
        {
            ErrorMessage = "Settlement amount must be greater than zero.";
            return;
        }

        var request = new RecordSettlementRequest(
            GroupId,
            FromAccount.AccountId,
            ToAccount.AccountId,
            amount);

        _pendingIdempotencyKey ??= Guid.NewGuid().ToString("N");

        var succeeded = await RunBusyAsync(async () =>
        {
            await _apiClient.PostSettlementAsync(GroupId, request, _pendingIdempotencyKey);
            _pendingIdempotencyKey = null;
            await Shell.Current.GoToAsync("..");
        });

        if (succeeded)
        {
            _pendingIdempotencyKey = null;
        }
    }
}
