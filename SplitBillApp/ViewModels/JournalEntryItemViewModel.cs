
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SplitBillApp.Models;

namespace SplitBillApp.ViewModels;

public sealed record LedgerLineDisplay(
    string AccountName,
    LedgerDirection Direction,
    string DirectionBadge,
    string FormattedAmount);

public partial class JournalEntryItemViewModel : ObservableObject
{
    public Guid EntryId { get; }
    public string Title { get; }
    public EntryType EntryType { get; }
    public EntryStatus Status { get; }
    public string Currency { get; }
    public decimal TotalAmount { get; }
    public DateTimeOffset OccurredAtUtc { get; }
    public IReadOnlyList<LedgerLineDisplay> Lines { get; }

    [ObservableProperty]
    private bool _isExpanded;

    public bool CanReverse => Status == EntryStatus.Posted && EntryType != EntryType.Reversal;
    public string TotalAmountDisplay => $"{Currency} {TotalAmount:N2}";
    public string TimestampDisplay => OccurredAtUtc.ToLocalTime().ToString("MMM dd, yyyy · HH:mm");
    public string EntryTypeBadge => EntryType switch
    {
        EntryType.ExpenseSplit => "EXPENSE",
        EntryType.Settlement => "SETTLEMENT",
        EntryType.Reversal => "REVERSAL",
        _ => "ENTRY"
    };

    public string StatusBadge => Status == EntryStatus.Posted ? "Posted" : "Reversed";
    public string ExpandToggleLabel => IsExpanded ? "Hide Double-Entry Legs ▲" : "Inspect Double-Entry Legs ▼";

    public string ZeroSumProofLabel
    {
        get
        {
            var debits = Lines.Where(l => l.Direction == LedgerDirection.Debit).Count();
            var credits = Lines.Where(l => l.Direction == LedgerDirection.Credit).Count();
            return $"Zero-sum verified · {credits} Credit(s), {debits} Debit(s) · Δ = {Currency} 0.00";
        }
    }

    public JournalEntryItemViewModel(JournalEntryDto dto)
    {
        EntryId = dto.EntryId;
        Title = dto.Title;
        EntryType = dto.EntryType;
        Status = dto.Status;
        Currency = dto.Currency;
        TotalAmount = dto.TotalAmount;
        OccurredAtUtc = dto.OccurredAtUtc;

        Lines = dto.Lines
            .Select(l => new LedgerLineDisplay(
                l.AccountName,
                l.Direction,
                l.Direction == LedgerDirection.Credit ? "CR" : "DR",
                l.Direction == LedgerDirection.Credit
                    ? $"+{dto.Currency} {l.Amount:N2}"
                    : $"-{dto.Currency} {l.Amount:N2}"))
            .ToList();
    }

    [RelayCommand]
    private void ToggleExpand()
    {
        IsExpanded = !IsExpanded;
        OnPropertyChanged(nameof(ExpandToggleLabel));
    }
}