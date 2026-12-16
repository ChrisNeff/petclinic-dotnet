using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Entities;
using Shouldly;

namespace PetClinic.Tests.Integration;

/// <summary>
/// Create, update and delete tests for /api/owners. They run against a separate database from
/// the read tests, and each test arranges its own owners instead of changing seed rows.
/// </summary>
public sealed class OwnersApiWriteTests : IClassFixture<PetClinicApiFactory>
{
    private readonly PetClinicApiFactory _factory;
    private readonly HttpClient _client;

    public OwnersApiWriteTests(PetClinicApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static Dictionary<string, string> ValidOwnerJson() =>
        new()
        {
            ["firstName"] = "Test",
            ["lastName"] = $"Owner{Guid.NewGuid():N}",
            ["address"] = "1 Test St.",
            ["city"] = "Madison",
            ["telephone"] = "6085550000",
        };

    private Task<Owner> InsertOwnerAsync(Action<Owner>? configure = null) =>
        _factory.WithDbAsync(async db =>
        {
            var owner = new Owner
            {
                FirstName = "Existing",
                LastName = $"Owner{Guid.NewGuid():N}",
                Address = "2 Test St.",
                City = "Monona",
                Telephone = "6085551111",
            };
            configure?.Invoke(owner);
            db.Owners.Add(owner);
            await db.SaveChangesAsync();
            return owner;
        });

    private Task<Owner?> FindOwnerAsync(int id) =>
        _factory.WithDbAsync(db => db.Owners.AsNoTracking().SingleOrDefaultAsync(o => o.Id == id));

    [Fact]
    public async Task Create_with_a_valid_owner_returns_201_with_location_and_saves_it()
    {
        var body = ValidOwnerJson();

        var response = await _client.PostAsJsonAsync("/api/owners", body);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<Owner>())!;
        created.Id.ShouldBeGreaterThan(0);
        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/owners/{created.Id}");

        var saved = await FindOwnerAsync(created.Id);
        saved.ShouldNotBeNull();
        saved.FirstName.ShouldBe(body["firstName"]);
        saved.LastName.ShouldBe(body["lastName"]);
        saved.Address.ShouldBe(body["address"]);
        saved.City.ShouldBe(body["city"]);
        saved.Telephone.ShouldBe(body["telephone"]);
    }

    [Fact]
    public async Task Create_then_GetById_returns_the_new_owner_with_no_pets()
    {
        var created = (
            await (
                await _client.PostAsJsonAsync("/api/owners", ValidOwnerJson())
            ).Content.ReadFromJsonAsync<Owner>()
        )!;

        var response = await _client.GetAsync($"/api/owners/{created.Id}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var owner = (await response.Content.ReadFromJsonAsync<Owner>())!;
        owner.Id.ShouldBe(created.Id);
        owner.LastName.ShouldBe(created.LastName);
        owner.Pets.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("firstName")]
    [InlineData("lastName")]
    [InlineData("address")]
    [InlineData("city")]
    [InlineData("telephone")]
    public async Task Create_with_a_blank_required_field_returns_400_and_saves_nothing(string field)
    {
        var body = ValidOwnerJson();
        body[field] = "";
        var countBefore = await _factory.WithDbAsync(db => db.Owners.CountAsync());

        var response = await _client.PostAsJsonAsync("/api/owners", body);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Keys.ShouldContain(k =>
            string.Equals(k, field, StringComparison.OrdinalIgnoreCase)
        );
        (await _factory.WithDbAsync(db => db.Owners.CountAsync())).ShouldBe(countBefore);
    }

    [Fact]
    public async Task Update_an_existing_owner_returns_204_and_saves_every_field()
    {
        var existing = await InsertOwnerAsync();
        var changed = new Owner
        {
            Id = existing.Id,
            FirstName = "Changed",
            LastName = existing.LastName + "X",
            Address = "3 Changed Rd.",
            City = "Windsor",
            Telephone = "6085552222",
        };

        var response = await _client.PutAsJsonAsync($"/api/owners/{existing.Id}", changed);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var saved = (await FindOwnerAsync(existing.Id))!;
        saved.FirstName.ShouldBe(changed.FirstName);
        saved.LastName.ShouldBe(changed.LastName);
        saved.Address.ShouldBe(changed.Address);
        saved.City.ShouldBe(changed.City);
        saved.Telephone.ShouldBe(changed.Telephone);
    }

    [Fact]
    public async Task Update_with_a_body_id_that_differs_from_the_route_id_returns_400_and_changes_nothing()
    {
        var existing = await InsertOwnerAsync();
        var other = await InsertOwnerAsync();
        var body = new Owner
        {
            Id = other.Id,
            FirstName = "Changed",
            LastName = "Changed",
            Address = "Changed",
            City = "Changed",
            Telephone = "Changed",
        };

        var response = await _client.PutAsJsonAsync($"/api/owners/{existing.Id}", body);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await FindOwnerAsync(existing.Id))!.FirstName.ShouldBe(existing.FirstName);
        (await FindOwnerAsync(other.Id))!.FirstName.ShouldBe(other.FirstName);
    }

    [Fact]
    public async Task Update_with_a_blank_required_field_returns_400_and_changes_nothing()
    {
        var existing = await InsertOwnerAsync();
        var body = new Owner
        {
            Id = existing.Id,
            FirstName = "",
            LastName = existing.LastName,
            Address = existing.Address,
            City = "Changed",
            Telephone = existing.Telephone,
        };

        var response = await _client.PutAsJsonAsync($"/api/owners/{existing.Id}", body);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await FindOwnerAsync(existing.Id))!.City.ShouldBe(existing.City);
    }

    [Fact]
    public async Task Update_for_an_unknown_id_returns_404_and_creates_nothing()
    {
        var unknownId = await _factory.WithDbAsync(db => db.Owners.MaxAsync(o => o.Id)) + 1000;
        var body = new Owner
        {
            Id = unknownId,
            FirstName = "Ghost",
            LastName = "Ghost",
            Address = "Nowhere",
            City = "Nowhere",
            Telephone = "0",
        };

        var response = await _client.PutAsJsonAsync($"/api/owners/{unknownId}", body);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await FindOwnerAsync(unknownId)).ShouldBeNull();
    }

    [Fact]
    public async Task Delete_an_existing_owner_returns_204_and_removes_it()
    {
        var existing = await InsertOwnerAsync();

        var response = await _client.DeleteAsync($"/api/owners/{existing.Id}");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await FindOwnerAsync(existing.Id)).ShouldBeNull();
        (await _client.GetAsync($"/api/owners/{existing.Id}")).StatusCode.ShouldBe(
            HttpStatusCode.NotFound
        );
    }

    [Fact]
    public async Task Delete_an_owner_with_pets_and_visits_also_removes_the_pets_and_visits()
    {
        var petTypeId = await _factory.WithDbAsync(db =>
            db.PetTypes.Select(t => t.Id).FirstAsync()
        );
        var existing = await InsertOwnerAsync(o =>
            o.Pets.Add(
                new Pet
                {
                    Name = "Rex",
                    BirthDate = new DateOnly(2020, 1, 1),
                    PetTypeId = petTypeId,
                    Visits =
                    {
                        new Visit { VisitDate = new DateOnly(2024, 5, 1), Description = "checkup" },
                    },
                }
            )
        );
        var petId = existing.Pets.Single().Id;
        var visitId = existing.Pets.Single().Visits.Single().Id;

        var response = await _client.DeleteAsync($"/api/owners/{existing.Id}");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await _factory.WithDbAsync(db => db.Pets.AnyAsync(p => p.Id == petId))).ShouldBeFalse();
        (
            await _factory.WithDbAsync(db => db.Visits.AnyAsync(v => v.Id == visitId))
        ).ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_for_an_unknown_id_returns_404_and_removes_nothing()
    {
        var unknownId = await _factory.WithDbAsync(db => db.Owners.MaxAsync(o => o.Id)) + 1000;
        var countBefore = await _factory.WithDbAsync(db => db.Owners.CountAsync());

        var response = await _client.DeleteAsync($"/api/owners/{unknownId}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await _factory.WithDbAsync(db => db.Owners.CountAsync())).ShouldBe(countBefore);
    }
}
