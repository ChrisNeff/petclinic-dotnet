using System.ComponentModel.DataAnnotations;
using PetClinic.Core.Validation;

namespace PetClinic.Core.Entities;

public class Visit : BaseEntity
{
    [RequiredDate] // BR-007
    public DateOnly VisitDate { get; set; }

    [Required] // BR-007
    public string Description { get; set; } = string.Empty;

    public int PetId { get; set; }
    public Pet? Pet { get; set; }
}
