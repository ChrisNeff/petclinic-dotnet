using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PetClinic.Core.Entities;
using PetClinic.Core.Interfaces;

namespace PetClinic.Web.Pages.Owners;

public class IndexModel : PageModel
{
    public const int PageSize = 50;

    private readonly IOwnerRepository _owners;

    public IndexModel(IOwnerRepository owners) => _owners = owners;

    public IReadOnlyList<Owner> Owners { get; set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? LastName { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;
    public bool HasNextPage { get; set; }

    public async Task OnGetAsync()
    {
        if (PageNumber < 1)
            PageNumber = 1;

        // Ask for one extra row to know whether a next page exists.
        var rows = await _owners.ListPageAsync(LastName, (PageNumber - 1) * PageSize, PageSize + 1);
        HasNextPage = rows.Count > PageSize;
        Owners = HasNextPage ? rows.Take(PageSize).ToList() : rows;
    }
}
