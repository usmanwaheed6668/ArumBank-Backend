using System.Linq.Expressions;
using ArumBank.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ArumBank.Infrastructure.Persistence;

public sealed class EfRepository<T>(BankingDbContext db) : IRepository<T> where T : class
{
    public async Task<T?> GetByIdAsync(object id, CancellationToken ct = default) =>
        await db.Set<T>().FindAsync([id], ct);

    public async Task<IReadOnlyList<T>> ListAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
    {
        IQueryable<T> query = db.Set<T>().AsNoTracking();
        if (predicate is not null) query = query.Where(predicate);
        return await query.ToListAsync(ct);
    }

    public IQueryable<T> Query() => db.Set<T>();

    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await db.Set<T>().AddAsync(entity, ct);

    public void Update(T entity) => db.Set<T>().Update(entity);

    public void Remove(T entity) => db.Set<T>().Remove(entity);
}

public sealed class UnitOfWork(BankingDbContext db) : IUnitOfWork
{
    private IDbContextTransaction? _currentTx;

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public async Task<IAsyncDisposable> BeginTransactionAsync(CancellationToken ct = default)
    {
        _currentTx = await db.Database.BeginTransactionAsync(ct);
        return _currentTx;
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTx is not null)
        {
            await _currentTx.CommitAsync(ct);
            await _currentTx.DisposeAsync();
            _currentTx = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTx is not null)
        {
            await _currentTx.RollbackAsync(ct);
            await _currentTx.DisposeAsync();
            _currentTx = null;
        }
    }
}
