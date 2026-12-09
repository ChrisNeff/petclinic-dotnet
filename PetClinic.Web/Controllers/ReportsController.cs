using Microsoft.AspNetCore.Mvc;
using PetClinic.Core.Interfaces;

namespace PetClinic.Web.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController : ControllerBase
{
    private const int MaxTake = 100;

    private readonly IOwnerRepository _owners;

    public ReportsController(IOwnerRepository owners) => _owners = owners;

    [HttpGet("owner-summary")]
    public async Task<IActionResult> GetOwnerSummary([FromQuery] int take = 20)
    {
        if (take < 1 || take > MaxTake)
        {
            ModelState.AddModelError(nameof(take), $"take must be between 1 and {MaxTake}.");
            return ValidationProblem();
        }

        return Ok(await _owners.GetSummariesAsync(take));
    }
}
