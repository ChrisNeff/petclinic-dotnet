using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;
using PetClinic.Core.Models;
using PetClinic.Infrastructure.Data;

namespace PetClinic.Infrastructure.Repositories;

public class OwnerRepository : Repository<Owner>, IOwnerRepository
{
    public OwnerRepository(AppDbContext db)
        : base(db) { }

    public async Task<IReadOnlyList<Owner>> ListPageAsync(string? lastName, int skip, int take)
    {
        var query = _db.Owners.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(lastName))
            query = query.Where(o => o.LastName.Contains(lastName));

        return await query
            .OrderBy(o => o.LastName)
            .ThenBy(o => o.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    public async Task<Owner?> GetByIdWithPetsAsync(int id) =>
        await _db
            .Owners.AsNoTracking()
            .Include(o => o.Pets)
                .ThenInclude(p => p.PetType)
            .Include(o => o.Pets)
                .ThenInclude(p => p.Visits)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IReadOnlyList<OwnerSummary>> GetSummariesAsync(int take) =>
        await _db
            .Owners.OrderBy(o => o.LastName)
            .ThenBy(o => o.Id)
            .Take(take)
            .Select(o => new OwnerSummary(
                o.Id,
                o.FirstName + " " + o.LastName,
                o.City,
                o.Pets.Count(),
                o.Pets.SelectMany(p => p.Visits).Count()
            ))
            .ToListAsync();
}
