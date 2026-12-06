using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using SplitBill.Domain.Services;
using SplitBill.Domain.ValueObjects;
using Xunit;

namespace SplitBill.Domain.Tests;

public sealed class MoneyAndSplitCalculatorTests
{
    [Theory]
    [InlineData(10.005)]
    [InlineData(33.333)]
    [InlineData(0.001)]
    public void MoneyCreate_WithMoreThanTwoDecimalPlaces_ThrowsInvalidPrecision(decimal badAmount)
    {
        var ex = Assert.Throws<DomainException>(() => Money.Create(badAmount, CurrencyCode.USD));
        Assert.Equal(DomainErrorCode.InvalidPrecision, ex.ErrorCode);
    }

    [Fact]
    public void MoneyAddition_WithMismatchedCurrencies_ThrowsCurrencyMismatch()
    {
        var npr = Money.Create(100m, CurrencyCode.NPR);
        var usd = Money.Create(10m, CurrencyCode.USD);

        var ex = Assert.Throws<DomainException>(() => _ = npr + usd);
        Assert.Equal(DomainErrorCode.CurrencyMismatch, ex.ErrorCode);
    }

    [Fact]
    public void EqualSplit_OneHundredAcrossThree_AwardsRemainderToFirstCanonicalAccount()
    {
        var id1 = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var id2 = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var id3 = Guid.Parse("00000000-0000-0000-0000-000000000003");

        // Deliberately pass in reverse order to prove canonical AccountId sorting.
        var allocations = SplitCalculator.CalculateEqualAllocations(100.00m, CurrencyCode.NPR, [id3, id1, id2]);

        Assert.Equal(3, allocations.Count);
        Assert.Equal(id1, allocations[0].AccountId);
        Assert.Equal(33.34m, allocations[0].Amount);
        Assert.Equal(id2, allocations[1].AccountId);
        Assert.Equal(33.33m, allocations[1].Amount);
        Assert.Equal(id3, allocations[2].AccountId);
        Assert.Equal(33.33m, allocations[2].Amount);
        Assert.Equal(100.00m, allocations.Sum(a => a.Amount));
    }

    [Fact]
    public void EqualSplit_OneCentAcrossThree_OmitsZeroAmountAllocations()
    {
        var id1 = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var id2 = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var id3 = Guid.Parse("00000000-0000-0000-0000-000000000003");

        var allocations = SplitCalculator.CalculateEqualAllocations(0.01m, CurrencyCode.USD, [id3, id2, id1]);

        var single = Assert.Single(allocations);
        Assert.Equal(id1, single.AccountId);
        Assert.Equal(0.01m, single.Amount);
    }

    [Fact]
    public void ExactSplit_WhenSumDoesNotMatchTotal_ThrowsSplitSumMismatch()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();

        var ex = Assert.Throws<DomainException>(() =>
            SplitCalculator.ValidateExactAllocations(
                100.00m,
                CurrencyCode.EUR,
                [new ExpenseSplitAllocation(id1, 60.00m), new ExpenseSplitAllocation(id2, 39.99m)]));

        Assert.Equal(DomainErrorCode.SplitSumMismatch, ex.ErrorCode);
    }

    [Fact]
    public void EqualSplit_WithDuplicateParticipant_ThrowsDuplicateParticipant()
    {
        var id1 = Guid.NewGuid();

        var ex = Assert.Throws<DomainException>(() =>
            SplitCalculator.CalculateEqualAllocations(50.00m, CurrencyCode.INR, [id1, id1]));

        Assert.Equal(DomainErrorCode.DuplicateParticipant, ex.ErrorCode);
    }
}