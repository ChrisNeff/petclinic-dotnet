using Microsoft.AspNetCore.Mvc;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;

namespace PetClinic.Web.Controllers;

[ApiController]
[Produces("application/json")]
public class VisitsController : ControllerBase
{
    private readonly IVisitRepository _visits;
    private readonly IRepository<Pet> _pets;

    public VisitsController(IVisitRepository visits, IRepository<Pet> pets)
    {
        _visits = visits;
        _pets = pets;
    }

    [HttpGet("api/pets/{petId:int}/visits")]
    public async Task<IActionResult> GetByPet(int petId)
    {
        if (!await _pets.ExistsAsync(petId))
            return NotFound();

        return Ok(await _visits.ListByPetAsync(petId));
    }

    [HttpPost("api/pets/{petId:int}/visits")]
    public async Task<IActionResult> Create(int petId, Visit visit)
    {
        if (!await _pets.ExistsAsync(petId))
            return NotFound(new { message = $"Pet {petId} not found." });

        visit.PetId = petId;
        if (!ModelState.IsValid)
            return ValidationProblem();

        await _visits.AddAsync(visit);
        return Created($"/api/pets/{petId}/visits/{visit.Id}", visit);
    }
}
