using System.Globalization;
using SplitBillApp.Models;

namespace SplitBillApp.Converters;

public sealed class NetBalanceToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is decimal amount)
        {
            if (amount > 0m) return Color.FromArgb("#15803D"); // Emerald green (owed to member)
            if (amount < 0m) return Color.FromArgb("#B91C1C"); // Crimson red (member owes)
        }

        return Color.FromArgb("#475569"); // Settled slate
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class NetBalanceToTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is decimal amount)
        {
            if (amount > 0m) return $"+{amount:F2}";
            if (amount < 0m) return $"-{Math.Abs(amount):F2}";
            return "0.00";
        }

        return "0.00";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AccountStatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AccountStatus.Frozen
            ? Color.FromArgb("#B45309")  // Amber warning for Frozen
            : Color.FromArgb("#0F766E"); // Teal for Active

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AccountStatusToActionTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AccountStatus.Frozen ? "Unfreeze" : "Freeze";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class IsFrozenAccountConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is AccountStatus.Frozen;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class GroupStatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is GroupStatus.Archived
            ? Color.FromArgb("#64748B")
            : Color.FromArgb("#1D4ED8");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class JournalStatusToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is JournalEntryStatus.Reversed
            ? Color.FromArgb("#B91C1C")
            : Color.FromArgb("#15803D");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class JournalEntryTypeToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            JournalEntryType.ExpenseSplit => Color.FromArgb("#1D4ED8"),
            JournalEntryType.Settlement => Color.FromArgb("#0F766E"),
            JournalEntryType.Reversal => Color.FromArgb("#9333EA"),
            _ => Color.FromArgb("#475569")
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
