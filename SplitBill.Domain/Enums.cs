namespace SplitBill.Domain.Enums;

// LEARN: Strongly typed enums in the Domain prevent "magic strings" like "npr" or "USD "
// from leaking into ledger calculations. Phase 2 DTO mapping converts incoming strings to this enum at the API boundary.
public enum CurrencyCode
{
    NPR = 1,
    USD = 2,
    INR = 3,
    EUR = 4
}

public enum GroupStatus
{
    Active = 1,
    Archived = 2
}

public enum AccountStatus
{
    Active = 1,
    Frozen = 2
}

public enum SplitMode
{
    Equal = 1,
    Exact = 2
}

public enum JournalEntryType
{
    ExpenseSplit = 1,
    Settlement = 2,
    Reversal = 3
}

public enum JournalEntryStatus
{
    Posted = 1,
    Reversed = 2
}

// LEARN: Aligned 1:1 with your MAUI RecordSettlementViewModel convention:
// Credit (+Amount) moves NetBalance toward positive (reduces debt / records payment out of pocket).
// Debit  (-Amount) moves NetBalance toward negative (increases debt / reduces receivable).
public enum LedgerDirection
{
    Credit = 1,
    Debit = 2
}