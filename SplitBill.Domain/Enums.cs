namespace SplitBill.Domain.Enums;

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

public enum InvitationStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3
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

public enum LedgerDirection
{
    Credit = 1,
    Debit = 2
}
