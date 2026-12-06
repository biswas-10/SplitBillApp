using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Configurations;

internal sealed class MemberAccountConfiguration : IEntityTypeConfiguration<MemberAccount>
{
    public void Configure(EntityTypeBuilder<MemberAccount> builder)
    {
        builder.ToTable("member_accounts");

        builder.HasKey(m => m.AccountId);
        builder.Property(m => m.AccountId).ValueGeneratedNever();

        builder.Property(m => m.GroupId).IsRequired();
        builder.Property(m => m.DisplayName).HasMaxLength(100).IsRequired();
        builder.Property(m => m.IsCurrentUser).IsRequired();
        builder.Property(m => m.Currency).HasConversion<string>().HasMaxLength(10).IsRequired();

        // LEARN: Explicit numeric(18,2) precision guarantees PostgreSQL never truncates or drifts decimals.
        builder.Property(m => m.NetBalance).HasPrecision(18, 2).IsRequired();
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        // LEARN: Protects NetBalance against lost-update race conditions when two expenses or settlements
        // hit the same MemberAccount simultaneously.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasIndex(m => m.GroupId);
    }
}