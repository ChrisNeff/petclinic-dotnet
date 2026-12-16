using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;
using PetClinic.Infrastructure.Data;

namespace PetClinic.Infrastructure.Repositories;

public class VisitRepository : Repository<Visit>, IVisitRepository
{
    public VisitRepository(AppDbContext db)
        : base(db) { }

    public async Task<IReadOnlyList<Visit>> ListByPetAsync(int petId) =>
        await _db
            .Visits.AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.VisitDate)
            .ThenBy(v => v.Id)
            .ToListAsync();
}
