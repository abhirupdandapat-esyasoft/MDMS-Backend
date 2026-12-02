using MDMS.Api.Data;
using MDMS.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Repositories.Implementations;

public class Repository<TEntity> : IRepository<TEntity>
    where TEntity : class
{
    protected readonly ApplicationDbContext Context;

    protected readonly DbSet<TEntity> DbSet;

    public Repository(ApplicationDbContext context)
    {
        Context = context;
        DbSet = context.Set<TEntity>();
    }

    public IQueryable<TEntity> Query(
        bool tracking = false)
    {
        return tracking
            ? DbSet.AsTracking()
            : DbSet.AsNoTracking();
    }

    public async Task<TEntity?> FindAsync(
        object[] keyValues,
        CancellationToken ct = default)
    {
        return await DbSet.FindAsync(keyValues, ct);
    }

    public void Add(TEntity entity)
    {
        DbSet.Add(entity);
    }

    public void AddRange(
        IEnumerable<TEntity> entities)
    {
        DbSet.AddRange(entities);
    }

    public void Remove(TEntity entity)
    {
        DbSet.Remove(entity);
    }

    public void RemoveRange(
        IEnumerable<TEntity> entities)
    {
        DbSet.RemoveRange(entities);
    }
}