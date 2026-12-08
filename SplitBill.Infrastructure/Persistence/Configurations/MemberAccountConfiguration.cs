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
        builder.Property(m => m.UserId).IsRequired();
        builder.Property(m => m.Username).HasMaxLength(24).IsRequired();
        builder.Property(m => m.DisplayName).HasMaxLength(100).IsRequired();
        builder.Property(m => m.IsCreator).IsRequired();
        builder.Property(m => m.Currency).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(m => m.NetBalance).HasPrecision(18, 2).IsRequired();
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(m => m.InvitationStatus).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.GroupId, m.UserId })
            .IsUnique()
            .HasDatabaseName("ux_member_accounts_group_user");

        builder.HasIndex(m => new { m.UserId, m.InvitationStatus })
            .HasDatabaseName("ix_member_accounts_user_invitation");
    }
}
