using System.ComponentModel.DataAnnotations;

namespace PetClinic.Core.Entities;

public class Owner : BaseEntity
{
    [Required] // BR-002
    public string FirstName { get; set; } = string.Empty;

    [Required] // BR-002
    public string LastName { get; set; } = string.Empty;

    [Required] // BR-002
    public string Address { get; set; } = string.Empty;

    [Required] // BR-002
    public string City { get; set; } = string.Empty;

    [Required] // BR-002
    public string Telephone { get; set; } = string.Empty;

    public ICollection<Pet> Pets { get; set; } = new List<Pet>();

    public string FullName => $"{FirstName} {LastName}";
}
