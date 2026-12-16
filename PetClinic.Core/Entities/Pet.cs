using System.ComponentModel.DataAnnotations;
using PetClinic.Core.Validation;

namespace PetClinic.Core.Entities;

public class Pet : BaseEntity
{
    [Required] // BR-005
    public string Name { get; set; } = string.Empty;

    [RequiredDate] // BR-005
    public DateOnly BirthDate { get; set; }

    public int OwnerId { get; set; }
    public Owner? Owner { get; set; }

    public int PetTypeId { get; set; }
    public PetType? PetType { get; set; }

    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
