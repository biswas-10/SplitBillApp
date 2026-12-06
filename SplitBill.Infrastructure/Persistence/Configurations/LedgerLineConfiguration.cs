using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Configurations;

internal sealed class LedgerLineConfiguration : IEntityTypeConfiguration<LedgerLine>
{
    public void Configure(EntityTypeBuilder<LedgerLine> builder)
    {
        builder.ToTable("ledger_lines");

        builder.HasKey(l => l.LedgerLineId);
        builder.Property(l => l.LedgerLineId).ValueGeneratedNever();

        builder.Property(l => l.JournalEntryId).IsRequired();
        builder.Property(l => l.AccountId).IsRequired();
        builder.Property(l => l.Direction).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(l => l.Amount).HasPrecision(18, 2).IsRequired();

        // SignedAmount is a computed Domain property, not a column in PostgreSQL.
        builder.Ignore(l => l.SignedAmount);

        builder.HasIndex(l => l.AccountId);
    }
}