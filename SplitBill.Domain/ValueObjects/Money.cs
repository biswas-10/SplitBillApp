using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;

namespace SplitBill.Domain.ValueObjects;

// LEARN: 'readonly record struct' gives value-based equality, zero heap allocation, and immutability.
// Every financial calculation goes through Money so decimal scale and currency rules are enforced in one place.
public readonly record struct Money
{
    public decimal Amount { get; }
    public CurrencyCode Currency { get; }

    private Money(decimal amount, CurrencyCode currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Money Create(decimal amount, CurrencyCode currency, bool allowZero = false, bool allowNegative = false)
    {
        // LEARN: Reject sub-cent values like 10.005m instead of silently rounding.
        // Silent rounding in financial APIs hides client bugs or payload tampering.
        // Note: decimal.Round(10.000m, 2) == 10.000m is true (trailing zeros are harmless),
        // while 10.005m != 10.01m is caught immediately.
        var rounded = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (rounded != amount)
        {
            throw new DomainException(
                DomainErrorCode.InvalidPrecision,
                $"Amount '{amount}' cannot have more than 2 decimal places.",
                new Dictionary<string, object?> { ["amount"] = amount });
        }

        if (!allowNegative && rounded < 0m)
        {
            throw new DomainException(
                DomainErrorCode.InvalidAmount,
                $"Amount '{rounded}' cannot be negative.",
                new Dictionary<string, object?> { ["amount"] = rounded });
        }

        if (!allowZero && rounded == 0m)
        {
            throw new DomainException(
                DomainErrorCode.InvalidAmount,
                "Amount must be greater than zero.",
                new Dictionary<string, object?> { ["amount"] = rounded });
        }

        return new Money(rounded, currency);
    }

    public static Money FromMinorUnits(long minorUnits, CurrencyCode currency, bool allowZero = false)
        => Create(minorUnits / 100m, currency, allowZero: allowZero, allowNegative: minorUnits < 0);

    // LEARN: Converting decimal currency to integer minor units (paisa/cents) eliminates fractional drift
    // when dividing across N people. Always use AwayFromZero for deterministic rounding.
    public long ToMinorUnits()
        => (long)decimal.Round(Amount * 100m, 0, MidpointRounding.AwayFromZero);

    public static Money operator +(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount + right.Amount, left.Currency);
    }

    public static Money operator -(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return new Money(left.Amount - right.Amount, left.Currency);
    }

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (left.Currency != right.Currency)
        {
            throw new DomainException(
                DomainErrorCode.CurrencyMismatch,
                $"Cannot combine '{left.Currency}' with '{right.Currency}'.",
                new Dictionary<string, object?>
                {
                    ["leftCurrency"] = left.Currency.ToString(),
                    ["rightCurrency"] = right.Currency.ToString()
                });
        }
    }
}