using DonationHub.Application.Abstractions.Persistence;
using DonationHub.Application.Shared.Paged;
using DonationHub.Domain.Primitives;
using DonationHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace DonationHub.Infrastructure.Repositories;

public class BaseRepository<TEntity>(AppDbContext context) : IBaseRepository<TEntity> where TEntity : Entity
{
    private readonly DbSet<TEntity> _dbSet = context.Set<TEntity>();

    public void Add(TEntity entity)
        => _dbSet.Add(entity);

    // delete without go to the soft-delete interceptor cause it didn't requrie SaveChangesAsync() to be called.
    public Task<int> DeleteAsync (Guid id, CancellationToken ct = default)
    {
        return _dbSet.Where(e => e.Id == id)
                .ExecuteDeleteAsync(ct);
    }

    public void Delete(TEntity entity)
        => _dbSet.Remove(entity);

    public IQueryable<TEntity> GetAll() 
        => _dbSet.AsNoTracking();
    

    public ValueTask<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _dbSet.FindAsync([id], cancellationToken);


    public void Update(TEntity entity)
        =>_dbSet.Update(entity);
    
    public IQueryable<TEntity> Find(Expression<Func<TEntity, bool>> expression)
        =>_dbSet.Where(expression);

    public Task<bool> AnyAsync(
        Expression<Func<TEntity, bool>> predicate,
        CancellationToken cancellationToken = default)
    {
        return _dbSet.AnyAsync(predicate, cancellationToken);
    }

    public Task<bool> IsExistAsync(Guid id, CancellationToken ct = default)
    {
        return _dbSet.AnyAsync(e => e.Id == id, ct);
    }
    
    // TODO: for updates
    public void SaveIncludes(Guid id, params string[] includes)
    {
        
    }

    public Task<TResult?> FirstOrDefaultAsync<TResult>(
        Expression<Func<TEntity, bool>> predicate, 
        Expression<Func<TEntity, TResult>> selectors,
        CancellationToken cancellationToken = default,
        bool ignoreQueryFilter = false,
        bool noTracking = false
        )
    {
        var query = _dbSet.AsQueryable();
        if (ignoreQueryFilter)
            query = query.IgnoreQueryFilters();

        if (noTracking)
            query = query.AsNoTracking();

        return query.Where(predicate)
            .Select(selectors)
            .FirstOrDefaultAsync(cancellationToken);

    }
    public Task<TEntity?> FirstOrDefaultAsync(
        Expression<Func<TEntity, bool>> predicate, 
        CancellationToken cancellationToken = default)
    {

        return _dbSet
            .Where(predicate)
            .FirstOrDefaultAsync(cancellationToken);
        
    }

    public Task<List<TEntity>> GetAllAsync(
        Expression<Func<TEntity, bool>>? predicate = null, 
        CancellationToken cancellationToken= default)
    {
        var query = _dbSet.AsNoTracking();

        if (predicate is not null)
            query = query.Where(predicate);

        return query.ToListAsync(cancellationToken);
    }


    public Task<List<TResult>> GetAllAsync<TResult>(
        Expression<Func<TEntity, bool>>? predicate,
        Expression<Func<TEntity, TResult>> selectors,
        CancellationToken cancellationToken = default,
        bool ignoreQueryFilter = false)
    {
        var query = _dbSet.AsNoTracking();

        if (predicate is not null)
            query = query.Where(predicate);

        return query
            .Select(selectors)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<TResult>> GetPagedResultAsync<TResult>(
        IQueryable<TResult> query,
        int? pageNumber,
        int? pageSize,
        CancellationToken ct = default)
    {
        var pagedResult = new PagedResult<TResult>()
        {
            PageSize = pageSize,
            PageNumber = pageNumber,
            TotalCount = await query.CountAsync(ct)
        };

        long skip = (long)(pagedResult.PageNumber!.Value - 1) * pagedResult.PageSize!.Value;

        if (skip >= pagedResult.TotalCount)
            return pagedResult;

        pagedResult.Items = await query
                            .Skip((int)skip)
                            .Take(pagedResult.PageSize.Value)
                            .ToListAsync(ct);
       
        return pagedResult;
    }
}
