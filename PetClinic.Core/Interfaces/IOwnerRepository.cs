using PetClinic.Core.Entities;
using PetClinic.Core.Models;

namespace PetClinic.Core.Interfaces;

public interface IOwnerRepository : IRepository<Owner>
{
    /// <summary>
    /// One page of owners ordered by last name, then id. When <paramref name="lastName"/> is set,
    /// only owners whose last name contains it (case-sensitive) are returned.
    /// </summary>
    Task<IReadOnlyList<Owner>> ListPageAsync(string? lastName, int skip, int take);
    Task<Owner?> GetByIdWithPetsAsync(int id);
    Task<IReadOnlyList<OwnerSummary>> GetSummariesAsync(int take);
}
