using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using PetClinic.Core.Entities;
using PetClinic.Infrastructure.Data;

namespace PetClinic.Tests.Integration;

/// <summary>
/// Hosts the real app against its own throwaway SQLite file. Program.cs migrates and seeds
/// the file on startup; the file is deleted when the factory is disposed.
/// </summary>
public sealed class PetClinicApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; } =
        Path.Combine(Path.GetTempPath(), $"petclinic-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={DatabasePath}");

    /// <summary>Runs <paramref name="action"/> against a fresh DbContext on the test database.</summary>
    public async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await action(db);
    }

    /// <summary>Owners declared with HasData in AppDbContext, read from the design-time model.</summary>
    public IReadOnlyList<Owner> SeedOwners() =>
        SeedRows<Owner>()
            .Select(r => new Owner
            {
                Id = Value<int>(r, "Id"),
                FirstName = Value<string>(r, "FirstName"),
                LastName = Value<string>(r, "LastName"),
                Address = Value<string>(r, "Address"),
                City = Value<string>(r, "City"),
                Telephone = Value<string>(r, "Telephone"),
            })
            .ToList();

    /// <summary>Pets declared with HasData in AppDbContext.</summary>
    public IReadOnlyList<Pet> SeedPets() =>
        SeedRows<Pet>()
            .Select(r => new Pet
            {
                Id = Value<int>(r, "Id"),
                Name = Value<string>(r, "Name"),
                BirthDate = Value<DateOnly>(r, "BirthDate"),
                OwnerId = Value<int>(r, "OwnerId"),
                PetTypeId = Value<int>(r, "PetTypeId"),
            })
            .ToList();

    /// <summary>Visits declared with HasData in AppDbContext.</summary>
    public IReadOnlyList<Visit> SeedVisits() =>
        SeedRows<Visit>()
            .Select(r => new Visit
            {
                Id = Value<int>(r, "Id"),
                PetId = Value<int>(r, "PetId"),
                VisitDate = Value<DateOnly>(r, "VisitDate"),
                Description = Value<string>(r, "Description"),
            })
            .ToList();

    private IEnumerable<IDictionary<string, object?>> SeedRows<T>()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // The runtime model omits HasData rows; the design-time model keeps them.
        var model = db.GetService<IDesignTimeModel>().Model;
        return model.FindEntityType(typeof(T))!.GetSeedData().ToList();
    }

    private static T Value<T>(IDictionary<string, object?> row, string column) =>
        row[column] is T value
            ? value
            : throw new InvalidOperationException(
                $"Seed column {column} is missing or not {typeof(T).Name}."
            );

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        // Pooled connections keep the file open on Windows.
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-shm", "-wal" })
            File.Delete(DatabasePath + suffix);
    }
}
