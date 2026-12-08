using Microsoft.EntityFrameworkCore;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence;

public sealed class SplitBillDbContext(DbContextOptions<SplitBillDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<ExpenseGroup> ExpenseGroups => Set<ExpenseGroup>();
    public DbSet<MemberAccount> MemberAccounts => Set<MemberAccount>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<LedgerLine> LedgerLines => Set<LedgerLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SplitBillDbContext).Assembly);
    }
}
