using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence.Configurations;

internal sealed class ExpenseGroupConfiguration : IEntityTypeConfiguration<ExpenseGroup>
{
    public void Configure(EntityTypeBuilder<ExpenseGroup> builder)
    {
        builder.ToTable("expense_groups");

        builder.HasKey(g => g.GroupId);

        // LEARN: Domain generates Guid IDs via Guid.NewGuid(). Marking ValueGeneratedNever() prevents
        // EF Core from confusing a client-generated Guid with an existing DB row when adding child entities.
        builder.Property(g => g.GroupId).ValueGeneratedNever();

        builder.Property(g => g.Name).HasMaxLength(100).IsRequired();

        // LEARN: Store enums as readable strings so SQL queries/migrations stay self-documenting
        // and adding/reordering enum members never breaks existing rows.
        builder.Property(g => g.Currency).HasConversion<string>().HasMaxLength(10).IsRequired();
        builder.Property(g => g.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(g => g.CreatedAtUtc).IsRequired();

        // LEARN: PostgreSQL built-in 'xmin' system column acts as a zero-overhead optimistic concurrency token.
        // Every UPDATE appends 'AND xmin = @originalXmin' and throws DbUpdateConcurrencyException if another
        // request modified this row after we read it.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasMany(g => g.Members)
            .WithOne()
            .HasForeignKey(m => m.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        // LEARN: Binds directly to the private '_members' backing field without exposing a public setter!
        builder.Navigation(g => g.Members)
            .HasField("_members")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}