using Microsoft.AspNetCore.Mvc;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;

namespace PetClinic.Web.Controllers;

[ApiController]
[Route("api/owners")]
[Produces("application/json")]
public class OwnersController : ControllerBase
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 100;

    private readonly IOwnerRepository _owners;

    public OwnersController(IOwnerRepository owners) => _owners = owners;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? lastName,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize
    )
    {
        if (page < 1)
            ModelState.AddModelError(nameof(page), "page must be 1 or greater.");
        if (pageSize < 1 || pageSize > MaxPageSize)
            ModelState.AddModelError(
                nameof(pageSize),
                $"pageSize must be between 1 and {MaxPageSize}."
            );
        if (!ModelState.IsValid)
            return ValidationProblem();

        return Ok(await _owners.ListPageAsync(lastName, (page - 1) * pageSize, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var owner = await _owners.GetByIdWithPetsAsync(id);
        return owner == null ? NotFound() : Ok(owner);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Owner owner)
    {
        if (!ModelState.IsValid)
            return ValidationProblem();

        await _owners.AddAsync(owner);
        return CreatedAtAction(nameof(GetById), new { id = owner.Id }, owner);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Owner owner)
    {
        if (id != owner.Id)
            return BadRequest();
        if (!ModelState.IsValid)
            return ValidationProblem();

        var existing = await _owners.GetByIdAsync(id);
        if (existing == null)
            return NotFound();

        await _owners.UpdateAsync(owner);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var owner = await _owners.GetByIdAsync(id);
        if (owner == null)
            return NotFound();

        await _owners.DeleteAsync(owner);
        return NoContent();
    }
}
