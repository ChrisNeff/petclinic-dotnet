using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Entities;

namespace PetClinic.Infrastructure.Data;

/// <summary>
/// Fills the database with generated sample data for local testing.
/// Output is deterministic: the same count always produces the same data.
/// </summary>
public static class BulkSeeder
{
    private const int BatchSize = 1_000;

    private static readonly string[] FirstNames =
    [
        "James",
        "Mary",
        "John",
        "Patricia",
        "Robert",
        "Jennifer",
        "Michael",
        "Linda",
        "William",
        "Elizabeth",
        "David",
        "Barbara",
        "Richard",
        "Susan",
        "Joseph",
        "Jessica",
        "Thomas",
        "Sarah",
        "Charles",
        "Karen",
        "Daniel",
        "Nancy",
        "Matthew",
        "Lisa",
    ];

    private static readonly string[] LastNames =
    [
        "Smith",
        "Johnson",
        "Williams",
        "Brown",
        "Jones",
        "Garcia",
        "Miller",
        "Davis",
        "Rodriguez",
        "Martinez",
        "Hernandez",
        "Lopez",
        "Wilson",
        "Anderson",
        "Taylor",
        "Moore",
    ];

    private static readonly string[] Cities =
    [
        "Madison",
        "Sun Prairie",
        "McFarland",
        "Windsor",
        "Monona",
        "Waunakee",
        "Middleton",
    ];

    private static readonly string[] Streets =
    [
        "Main St.",
        "Oak Ave.",
        "Maple Dr.",
        "Cedar Ln.",
        "Elm St.",
        "Pine Rd.",
        "Lake St.",
    ];

    private static readonly string[] PetNames =
    [
        "Leo",
        "Basil",
        "Rosy",
        "Jewel",
        "Iggy",
        "George",
        "Samantha",
        "Max",
        "Lucky",
        "Mulligan",
        "Freddy",
        "Sly",
        "Bella",
        "Charlie",
        "Daisy",
        "Milo",
    ];

    private static readonly string[] VisitReasons =
    [
        "rabies shot",
        "neutered",
        "spayed",
        "annual checkup",
        "dental cleaning",
        "vaccination",
        "skin rash",
        "limping",
        "ear infection",
        "weight check",
    ];

    /// <summary>Adds <paramref name="ownerCount"/> owners, each with 1 to 3 pets and 0 to 5 visits per pet.</summary>
    /// <returns>The total number of owners in the database afterwards.</returns>
    public static async Task<int> SeedAsync(
        AppDbContext db,
        int ownerCount,
        CancellationToken ct = default
    )
    {
        var random = new Random(42);
        var petTypeIds = await db.PetTypes.Select(t => t.Id).ToArrayAsync(ct);
        var today = new DateOnly(2026, 1, 1);

        for (var start = 0; start < ownerCount; start += BatchSize)
        {
            var end = Math.Min(start + BatchSize, ownerCount);
            for (var i = start; i < end; i++)
            {
                var owner = new Owner
                {
                    FirstName = Pick(random, FirstNames),
                    LastName = $"{Pick(random, LastNames)}{i + 1:D6}",
                    Address = $"{random.Next(1, 9999)} {Pick(random, Streets)}",
                    City = Pick(random, Cities),
                    Telephone = $"608{random.Next(0, 10_000_000):D7}",
                };

                var petCount = random.Next(1, 4);
                for (var p = 0; p < petCount; p++)
                {
                    var pet = new Pet
                    {
                        Name = Pick(random, PetNames),
                        BirthDate = today.AddDays(-random.Next(60, 365 * 15)),
                        PetTypeId = Pick(random, petTypeIds),
                    };

                    var visitCount = random.Next(0, 6);
                    for (var v = 0; v < visitCount; v++)
                    {
                        pet.Visits.Add(
                            new Visit
                            {
                                VisitDate = today.AddDays(-random.Next(0, 365 * 3)),
                                Description = Pick(random, VisitReasons),
                            }
                        );
                    }

                    owner.Pets.Add(pet);
                }

                db.Owners.Add(owner);
            }

            await db.SaveChangesAsync(ct);
            db.ChangeTracker.Clear();
        }

        return await db.Owners.CountAsync(ct);
    }

    private static T Pick<T>(Random random, T[] items) => items[random.Next(items.Length)];
}
