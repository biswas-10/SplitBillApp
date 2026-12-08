using Microsoft.EntityFrameworkCore;
using Npgsql;
using SplitBill.Application.Abstractions.Persistence;
using SplitBill.Application.Exceptions;
using SplitBill.Domain.Entities;

namespace SplitBill.Infrastructure.Persistence;

internal sealed class EfUnitOfWork(SplitBillDbContext dbContext) : IUnitOfWork
{
    private const string IdempotencyConstraintName = "ux_journal_entries_group_idempotency";
    private const string UsernameConstraintName = "ux_user_accounts_username";
    private const string PhoneConstraintName = "ux_user_accounts_phone";

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException(
                "The record was modified concurrently by another request. Please refresh and retry.",
                ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pgEx &&
                                           pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (pgEx.ConstraintName == IdempotencyConstraintName)
            {
                var failedEntry = dbContext.ChangeTracker.Entries<JournalEntry>().FirstOrDefault()?.Entity;
                dbContext.ChangeTracker.Clear();

                throw new DuplicateIdempotencyKeyException(
                    failedEntry?.GroupId ?? Guid.Empty,
                    failedEntry?.IdempotencyKey ?? string.Empty,
                    ex);
            }

            if (pgEx.ConstraintName == UsernameConstraintName)
            {
                var failedUser = dbContext.ChangeTracker.Entries<UserAccount>().FirstOrDefault()?.Entity;
                dbContext.ChangeTracker.Clear();

                throw new DuplicateUsernameException(failedUser?.Username ?? string.Empty, ex);
            }

            if (pgEx.ConstraintName == PhoneConstraintName)
            {
                var failedUser = dbContext.ChangeTracker.Entries<UserAccount>().FirstOrDefault()?.Entity;
                dbContext.ChangeTracker.Clear();

                throw new DuplicatePhoneNumberException(
                    $"{failedUser?.PhoneCountryCode}{failedUser?.PhoneNumber}", ex);
            }

            throw;
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct = default)
    {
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
