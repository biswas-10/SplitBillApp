using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Configurations;

internal sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("journal_entries");

        builder.HasKey(j => j.JournalEntryId);
        builder.Property(j => j.JournalEntryId).ValueGeneratedNever();

        builder.Property(j => j.GroupId).IsRequired();
        builder.Property(j => j.EntryType).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(j => j.Title).HasMaxLength(200).IsRequired();
        builder.Property(j => j.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.Property(j => j.ReversedEntryId);
        builder.Property(j => j.CreatedAtUtc).IsRequired();

        // Protects Posted -> Reversed transitions from concurrent double-reversal races.
        builder.Property<uint>("xmin").IsRowVersion();

        // LEARN: Database-level unique composite index guarantees idempotency even under concurrent retries.
        builder.HasIndex(j => new { j.GroupId, j.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("ux_journal_entries_group_idempotency");

        builder.HasIndex(j => new { j.GroupId, j.CreatedAtUtc });

        builder.HasMany(j => j.Lines)
            .WithOne()
            .HasForeignKey(l => l.JournalEntryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(j => j.Lines)
            .HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}