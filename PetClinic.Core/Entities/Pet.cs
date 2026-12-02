namespace PetClinic.Core.Entities;

public class Pet : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }

    public int OwnerId { get; set; }
    public Owner? Owner { get; set; }

    public int PetTypeId { get; set; }
    public PetType? PetType { get; set; }

    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
