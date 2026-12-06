using SplitBill.Domain.Entities;
using SplitBill.Domain.Enums;
using SplitBill.Domain.Exceptions;
using Xunit;

namespace SplitBill.Domain.Tests;

public sealed class ExpenseGroupTests
{
    [Fact]
    public void Create_WithValidInputs_InitializesCurrentUserAndMembersAtZeroBalance()
    {
        var clock = new FakeTimeProvider(GroupTestFixtures.FixedUtc);

        var group = ExpenseGroup.Create(
            "  Flat Expenses  ",
            CurrencyCode.NPR,
            "  Alice ",
            ["Bob", "Charlie"],
            clock);

        Assert.Equal("Flat Expenses", group.Name);
        Assert.Equal(CurrencyCode.NPR, group.Currency);
        Assert.Equal(GroupStatus.Active, group.Status);
        Assert.Equal(GroupTestFixtures.FixedUtc, group.CreatedAtUtc);
        Assert.Equal(3, group.Members.Count);

        var currentUser = Assert.Single(group.Members, m => m.IsCurrentUser);
        Assert.Equal("Alice", currentUser.DisplayName);
        Assert.All(group.Members, m =>
        {
            Assert.Equal(0.00m, m.NetBalance);
            Assert.Equal(AccountStatus.Active, m.Status);
            Assert.Equal(CurrencyCode.NPR, m.Currency);
            Assert.Equal(group.GroupId, m.GroupId);
        });
    }

    [Theory]
    [InlineData("alice")]
    [InlineData("ALICE")]
    [InlineData(" Bob ")]
    public void Create_WithCaseInsensitiveDuplicateMemberName_ThrowsDuplicateMemberName(string duplicateName)
    {
        var ex = Assert.Throws<DomainException>(() =>
            ExpenseGroup.Create("Trip", CurrencyCode.USD, "Alice", ["Bob", duplicateName]));

        Assert.Equal(DomainErrorCode.DuplicateMemberName, ex.ErrorCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankGroupName_ThrowsInvalidGroupName(string badName)
    {
        var ex = Assert.Throws<DomainException>(() =>
            ExpenseGroup.Create(badName, CurrencyCode.USD, "Alice", ["Bob"]));

        Assert.Equal(DomainErrorCode.InvalidGroupName, ex.ErrorCode);
    }

    [Fact]
    public void ArchivedGroup_BlocksMemberChanges()
    {
        var (group, _, bob, _) = GroupTestFixtures.CreateThreeMemberGroup();
        group.Archive();

        var addEx = Assert.Throws<DomainException>(() => group.AddMember("Dave"));
        var freezeEx = Assert.Throws<DomainException>(() => group.FreezeMember(bob.AccountId));

        Assert.Equal(DomainErrorCode.GroupArchived, addEx.ErrorCode);
        Assert.Equal(DomainErrorCode.GroupArchived, freezeEx.ErrorCode);
    }
}