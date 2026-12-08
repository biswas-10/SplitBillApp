using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Configurations;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("user_accounts");

        builder.HasKey(u => u.UserId);
        builder.Property(u => u.UserId).ValueGeneratedNever();

        builder.Property(u => u.Username).HasMaxLength(24).IsRequired();
        builder.Property(u => u.DisplayName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(256).IsRequired();
        builder.Property(u => u.PhoneCountryCode).HasMaxLength(6);
        builder.Property(u => u.PhoneNumber).HasMaxLength(10);
        builder.Property(u => u.CreatedAtUtc).IsRequired();

        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasIndex(u => u.Username)
            .IsUnique()
            .HasDatabaseName("ux_user_accounts_username");

        // LEARN: Partial unique index allows unlimited users without a phone number (both NULL),
        // while strictly blocking duplicate (PhoneCountryCode, PhoneNumber) pairs when provided.
        builder.HasIndex(u => new { u.PhoneCountryCode, u.PhoneNumber })
            .IsUnique()
            .HasDatabaseName("ux_user_accounts_phone")
            .HasFilter("\"PhoneCountryCode\" IS NOT NULL AND \"PhoneNumber\" IS NOT NULL");
    }
}
