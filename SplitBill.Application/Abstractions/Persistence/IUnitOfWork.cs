namespace SplitBill.Application.Abstractions.Persistence;

// LEARN: Having ExecuteInTransactionAsync on IUnitOfWork lets Application define transaction
// boundaries (atomicity across JournalEntry + MemberAccount updates) without knowing about DbContext.
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task<TResult> ExecuteInTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken ct = default);
}