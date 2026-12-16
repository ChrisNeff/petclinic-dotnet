using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Entities;
using Shouldly;

namespace PetClinic.Tests.Integration;

/// <summary>
/// Read-only tests for /api/owners. This class's factory owns its database, so the data is
/// exactly the HasData seed from AppDbContext.
/// </summary>
public sealed class OwnersApiReadTests : IClassFixture<PetClinicApiFactory>
{
    private readonly PetClinicApiFactory _factory;
    private readonly HttpClient _client;
    private readonly IReadOnlyList<Owner> _seedOwners;

    public OwnersApiReadTests(PetClinicApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _seedOwners = factory.SeedOwners();
    }

    // SQLite orders TEXT with BINARY collation, which matches ordinal comparison.
    private IReadOnlyList<Owner> SeedOwnersInApiOrder() =>
        _seedOwners.OrderBy(o => o.LastName, StringComparer.Ordinal).ThenBy(o => o.Id).ToList();

    private async Task<List<Owner>> GetOwnersAsync(string url)
    {
        var response = await _client.GetAsync(url);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<List<Owner>>())!;
    }

    [Fact]
    public async Task Factory_points_the_app_at_its_own_throwaway_database()
    {
        var connectionString = await _factory.WithDbAsync(db =>
            Task.FromResult(db.Database.GetConnectionString())
        );

        connectionString.ShouldBe($"Data Source={_factory.DatabasePath}");
        File.Exists(_factory.DatabasePath).ShouldBeTrue();
    }

    [Fact]
    public async Task GetAll_without_parameters_returns_every_seed_owner_ordered_by_last_name_then_id()
    {
        _seedOwners.Count.ShouldBeLessThanOrEqualTo(
            50,
            "the default page must hold the whole seed for this test"
        );

        var owners = await GetOwnersAsync("/api/owners");

        owners.Select(o => o.Id).ShouldBe(SeedOwnersInApiOrder().Select(o => o.Id));
    }

    [Fact]
    public async Task GetAll_returns_the_seed_values_for_each_owner()
    {
        var owners = await GetOwnersAsync("/api/owners");

        foreach (var seed in _seedOwners)
        {
            var owner = owners.Single(o => o.Id == seed.Id);
            owner.FirstName.ShouldBe(seed.FirstName);
            owner.LastName.ShouldBe(seed.LastName);
            owner.Address.ShouldBe(seed.Address);
            owner.City.ShouldBe(seed.City);
            owner.Telephone.ShouldBe(seed.Telephone);
        }
    }

    [Fact]
    public async Task GetAll_with_page_and_page_size_returns_that_slice_of_the_ordered_list()
    {
        _seedOwners.Count.ShouldBeGreaterThanOrEqualTo(
            6,
            "page 2 of size 3 needs at least 6 seed owners"
        );

        var owners = await GetOwnersAsync("/api/owners?page=2&pageSize=3");

        owners.Select(o => o.Id).ShouldBe(SeedOwnersInApiOrder().Skip(3).Take(3).Select(o => o.Id));
    }

    [Fact]
    public async Task GetAll_with_page_size_1_returns_only_the_first_owner()
    {
        var owners = await GetOwnersAsync("/api/owners?pageSize=1");

        owners.Select(o => o.Id).ShouldBe([SeedOwnersInApiOrder()[0].Id]);
    }

    [Fact]
    public async Task GetAll_with_page_size_at_the_maximum_of_100_is_accepted()
    {
        var owners = await GetOwnersAsync("/api/owners?pageSize=100");

        owners.Count.ShouldBe(Math.Min(100, _seedOwners.Count));
    }

    [Fact]
    public async Task GetAll_with_a_page_past_the_end_returns_an_empty_list()
    {
        var pastLastPage = _seedOwners.Count + 1;

        var owners = await GetOwnersAsync($"/api/owners?page={pastLastPage}&pageSize=1");

        owners.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, 50, "page")]
    [InlineData(-1, 50, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    public async Task GetAll_with_out_of_range_paging_returns_400_naming_the_parameter(
        int page,
        int pageSize,
        string invalidParameter
    )
    {
        var response = await _client.GetAsync($"/api/owners?page={page}&pageSize={pageSize}");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Keys.ShouldBe([invalidParameter]);
    }

    [Fact]
    public async Task GetAll_with_last_name_returns_owners_whose_last_name_contains_the_term_anywhere()
    {
        // A mid-word fragment of a repeated last name, so a prefix-only match would fail.
        var lastName = _seedOwners
            .GroupBy(o => o.LastName)
            .OrderByDescending(g => g.Count())
            .First()
            .Key;
        var term = lastName.Substring(1, 3);
        var expected = SeedOwnersInApiOrder()
            .Where(o => o.LastName.Contains(term, StringComparison.Ordinal))
            .ToList();
        expected.ShouldNotBeEmpty();

        var owners = await GetOwnersAsync($"/api/owners?lastName={Uri.EscapeDataString(term)}");

        owners.Select(o => o.Id).ShouldBe(expected.Select(o => o.Id));
    }

    [Fact]
    public async Task GetAll_last_name_filter_is_case_sensitive()
    {
        var lastName = _seedOwners.First().LastName;
        var term = lastName.ToUpperInvariant();
        term.ShouldNotBe(lastName, "the seed name must contain lower-case letters for this test");
        var expected = _seedOwners
            .Where(o => o.LastName.Contains(term, StringComparison.Ordinal))
            .ToList();

        var owners = await GetOwnersAsync($"/api/owners?lastName={Uri.EscapeDataString(term)}");

        owners.Select(o => o.Id).ShouldBe(expected.Select(o => o.Id), ignoreOrder: true);
        owners.ShouldNotContain(o => o.Id == _seedOwners.First().Id);
    }

    [Fact]
    public async Task GetAll_with_a_last_name_that_matches_nobody_returns_an_empty_list()
    {
        var owners = await GetOwnersAsync($"/api/owners?lastName=NoSuchOwner{Guid.NewGuid():N}");

        owners.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetById_for_a_seed_owner_returns_the_owner_with_pets_pet_types_and_visits()
    {
        var seedPets = _factory.SeedPets();
        var seedVisits = _factory.SeedVisits();
        // The seed owner with the most visits exercises every level of the graph.
        var seedOwner = _seedOwners
            .OrderByDescending(o =>
                seedVisits.Count(v => seedPets.Any(p => p.Id == v.PetId && p.OwnerId == o.Id))
            )
            .First();
        var expectedPets = seedPets.Where(p => p.OwnerId == seedOwner.Id).ToList();

        var response = await _client.GetAsync($"/api/owners/{seedOwner.Id}");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var owner = (await response.Content.ReadFromJsonAsync<Owner>())!;
        owner.Id.ShouldBe(seedOwner.Id);
        owner.LastName.ShouldBe(seedOwner.LastName);
        owner.Pets.Select(p => p.Id).ShouldBe(expectedPets.Select(p => p.Id), ignoreOrder: true);
        foreach (var pet in owner.Pets)
        {
            var seedPet = expectedPets.Single(p => p.Id == pet.Id);
            pet.Name.ShouldBe(seedPet.Name);
            pet.PetType.ShouldNotBeNull();
            pet.PetType.Id.ShouldBe(seedPet.PetTypeId);
            pet.Visits.Select(v => v.Id)
                .ShouldBe(
                    seedVisits.Where(v => v.PetId == pet.Id).Select(v => v.Id),
                    ignoreOrder: true
                );
        }
    }

    [Fact]
    public async Task GetById_for_an_unknown_id_returns_404()
    {
        var unknownId = _seedOwners.Max(o => o.Id) + 1000;

        var response = await _client.GetAsync($"/api/owners/{unknownId}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
