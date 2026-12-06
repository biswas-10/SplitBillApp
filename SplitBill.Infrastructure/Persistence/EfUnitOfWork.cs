using Microsoft.EntityFrameworkCore;
using Npgsql;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence;

internal sealed class EfUnitOfWork(SplitBillDbContext dbContext) : IUnitOfWork
{
    private const string IdempotencyConstraintName = "ux_journal_entries_group_idempotency";

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // LEARN: When xmin mismatches on MemberAccount, JournalEntry, or ExpenseGroup,
            // EF Core throws DbUpdateConcurrencyException. Translating it here keeps Npgsql/EF details out of Application.
            throw new ConcurrencyConflictException(
                "The record was modified concurrently by another request. Please refresh and retry.",
                ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx &&
                                           pgEx.SqlState == PostgresErrorCodes.UniqueViolation &&
                                           pgEx.ConstraintName == IdempotencyConstraintName)
        {
            // LEARN: Clear failed ChangeTracker entries so subsequent winner lookup sees clean DB state.
            var failedEntry = dbContext.ChangeTracker.Entries<JournalEntry>().FirstOrDefault()?.Entity;
            dbContext.ChangeTracker.Clear();

            throw new DuplicateIdempotencyKeyException(
                failedEntry?.GroupId ?? Guid.Empty,
                failedEntry?.IdempotencyKey ?? string.Empty,
                ex);
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct = default)
    {
        // LEARN: Explicit DB transaction ensures JournalEntry + LedgerLines + MemberAccount.NetBalance updates
        // commit or roll back together atomically (all-or-nothing).
        await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}