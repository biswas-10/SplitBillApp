
using System.Globalization;
using SplitBillApp.Models;

namespace SplitBillApp.Converters;

public sealed class InvertedBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : false;
}

public sealed class IsNotNullOrEmptyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value switch
        {
            string s => !string.IsNullOrWhiteSpace(s),
            int count => count > 0,
            _ => value is not null
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class BalanceToSemanticColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var amount = value is decimal d ? d : 0m;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var resources = Application.Current?.Resources;

        string key = amount switch
        {
            > 0.009m => isDark ? "PositiveTextDark" : "PositiveTextLight",
            < -0.009m => isDark ? "NegativeTextDark" : "NegativeTextLight",
            _ => isDark ? "TextSecondaryDark" : "TextSecondaryLight"
        };

        return resources is not null && resources.TryGetValue(key, out var color)
            ? color
            : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class BalanceToBadgeBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var amount = value is decimal d ? d : 0m;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var resources = Application.Current?.Resources;

        string key = amount switch
        {
            > 0.009m => isDark ? "PositiveBgDark" : "PositiveBgLight",
            < -0.009m => isDark ? "NegativeBgDark" : "NegativeBgLight",
            _ => isDark ? "NeutralBgDark" : "NeutralBgLight"
        };

        return resources is not null && resources.TryGetValue(key, out var color)
            ? color
            : Colors.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AccountStatusToBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var status = value is AccountStatus s ? s : AccountStatus.Active;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var key = status == AccountStatus.Frozen
            ? (isDark ? "WarningBgDark" : "WarningBgLight")
            : (isDark ? "PositiveBgDark" : "PositiveBgLight");

        return Application.Current?.Resources.TryGetValue(key, out var color) == true
            ? color
            : Colors.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AccountStatusToTextColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var status = value is AccountStatus s ? s : AccountStatus.Active;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var key = status == AccountStatus.Frozen
            ? (isDark ? "WarningTextDark" : "WarningTextLight")
            : (isDark ? "PositiveTextDark" : "PositiveTextLight");

        return Application.Current?.Resources.TryGetValue(key, out var color) == true
            ? color
            : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class LedgerDirectionToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var dir = value is LedgerDirection d ? d : LedgerDirection.Debit;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var key = dir == LedgerDirection.Credit
            ? (isDark ? "PositiveTextDark" : "PositiveTextLight")
            : (isDark ? "NegativeTextDark" : "NegativeTextLight");

        return Application.Current?.Resources.TryGetValue(key, out var color) == true
            ? color
            : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class EntryStatusToBgConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var status = value is EntryStatus s ? s : EntryStatus.Posted;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var key = status == EntryStatus.Reversed
            ? (isDark ? "NeutralBgDark" : "NeutralBgLight")
            : (isDark ? "PrimarySoftDark" : "PrimarySoftLight");

        return Application.Current?.Resources.TryGetValue(key, out var color) == true
            ? color
            : Colors.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class EntryStatusToTextColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var status = value is EntryStatus s ? s : EntryStatus.Posted;
        var isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var key = status == EntryStatus.Reversed
            ? (isDark ? "TextSecondaryDark" : "TextSecondaryLight")
            : (isDark ? "PrimaryDark" : "Primary");

        return Application.Current?.Resources.TryGetValue(key, out var color) == true
            ? color
            : Colors.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}