namespace PetClinic.Core.Models;

public record OwnerSummary(int OwnerId, string Name, string City, int PetCount, int VisitCount);
