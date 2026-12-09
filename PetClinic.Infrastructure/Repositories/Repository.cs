using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;
using PetClinic.Infrastructure.Data;

namespace PetClinic.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    protected readonly AppDbContext _db;

    public Repository(AppDbContext db) => _db = db;

    public async Task<T?> GetByIdAsync(int id) =>
        await _db.Set<T>().FindAsync(id);

    public async Task<bool> ExistsAsync(int id) =>
        await _db.Set<T>().AnyAsync(e => e.Id == id);

    public async Task<IReadOnlyList<T>> ListAsync() =>
        await _db.Set<T>().AsNoTracking().ToListAsync();

    public async Task<T> AddAsync(T entity)
    {
        _db.Set<T>().Add(entity);
        await _db.SaveChangesAsync();
        return entity;
    }

    public async Task UpdateAsync(T entity)
    {
        // A different instance with the same key may already be tracked (e.g. the caller
        // loaded it to check existence); copy values onto it instead of attaching a second one.
        var tracked = await _db.Set<T>().FindAsync(entity.Id);
        if (tracked is not null && !ReferenceEquals(tracked, entity))
            _db.Entry(tracked).CurrentValues.SetValues(entity);
        else
            _db.Entry(entity).State = EntityState.Modified;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(T entity)
    {
        _db.Set<T>().Remove(entity);
        await _db.SaveChangesAsync();
    }
}
