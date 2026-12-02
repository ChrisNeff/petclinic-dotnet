using System.ComponentModel.DataAnnotations;

namespace PetClinic.Core.Entities;

public class Visit : BaseEntity
{
    public DateOnly VisitDate { get; set; }
    [Required] // BR-007
    public string Description { get; set; } = string.Empty;

    public int PetId { get; set; }
    public Pet? Pet { get; set; }
}
