namespace MDMS.Api.Repositories.Interfaces;

public interface IUnitOfWork
{
    IUserRepository Users { get; }

    IMeterRepository Meters { get; }

    IRepository<TEntity> GetRepository<TEntity>()
    where TEntity : class;
    
    Task<int> SaveChangesAsync(
        CancellationToken ct = default);

    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken ct = default);
}