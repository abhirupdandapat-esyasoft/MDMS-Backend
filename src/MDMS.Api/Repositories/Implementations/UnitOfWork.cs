using MDMS.Api.Data;
using MDMS.Api.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Api.Repositories.Implementations;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public IUserRepository Users { get; }

    public IMeterRepository Meters { get; }

    public IRepository<TEntity> GetRepository<TEntity>()
    where TEntity : class
{
    return new Repository<TEntity>(_context);
}

    public UnitOfWork(
        ApplicationDbContext context,
        IUserRepository users,
        IMeterRepository meters)
    {
        _context = context;
        Users = users;
        Meters = meters;
    }

    public async Task<int> SaveChangesAsync(
        CancellationToken ct = default)
    {
        return await _context.SaveChangesAsync(ct);
    }

    public async Task<TResult>
        ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken ct = default)
    {
        if (_context.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "A transaction is already active.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(ct);

        try
        {
            var result = await operation(ct);

            await _context.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);

            return result;
        }
        catch
        {
            _context.ChangeTracker.Clear();

            throw;
        }
    }
}