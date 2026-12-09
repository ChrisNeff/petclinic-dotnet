using Microsoft.AspNetCore.Mvc;
using PetClinic.Core.Interfaces;

namespace PetClinic.Web.Controllers;

public record OwnerSummary(int OwnerId, string Name, string City, int PetCount, int VisitCount);

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController : ControllerBase
{
    private readonly IOwnerRepository _owners;

    public ReportsController(IOwnerRepository owners) => _owners = owners;

    [HttpGet("owner-summary")]
    public IActionResult GetOwnerSummary([FromQuery] int take = 20)
    {
        var owners = _owners.ListAsync().GetAwaiter().GetResult();

        var summary = new List<OwnerSummary>();
        foreach (var owner in owners.OrderBy(o => o.LastName).Take(take))
        {
            var details = _owners.GetByIdWithPetsAsync(owner.Id).GetAwaiter().GetResult();
            if (details == null) continue;

            summary.Add(new OwnerSummary(
                details.Id,
                details.FullName,
                details.City,
                details.Pets.Count,
                details.Pets.Sum(p => p.Visits.Count)));
        }

        return Ok(summary);
    }
}
