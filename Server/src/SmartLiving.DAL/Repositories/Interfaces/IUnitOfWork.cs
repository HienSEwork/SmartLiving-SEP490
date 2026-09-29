namespace SmartLiving.DAL.Repositories.Interfaces;

/// <summary>Commits the changes collected by the repositories of one request as a single transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Runs <paramref name="work"/> in an explicit database transaction (for multi-step writes).</summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken);
}
