namespace MDMS.Api.Repositories.Interfaces;

public interface IRepository<TEntity>
    where TEntity : class
{
    IQueryable<TEntity> Query(bool tracking = false);

    Task<TEntity?> FindAsync(
        object[] keyValues,
        CancellationToken ct = default);

    void Add(TEntity entity);

    void AddRange(IEnumerable<TEntity> entities);

    void Remove(TEntity entity);

    void RemoveRange(IEnumerable<TEntity> entities);
}