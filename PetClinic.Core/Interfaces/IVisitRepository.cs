using PetClinic.Core.Entities;

namespace PetClinic.Core.Interfaces;

public interface IVisitRepository : IRepository<Visit>
{
    /// <summary>Visits for one pet, newest first.</summary>
    Task<IReadOnlyList<Visit>> ListByPetAsync(int petId);
}
