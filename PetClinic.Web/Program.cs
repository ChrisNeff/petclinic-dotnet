using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PetClinic.Core.Interfaces;
using PetClinic.Infrastructure.Data;
using PetClinic.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

var seedBulkIndex = Array.IndexOf(args, "--seed-bulk");
var seedBulkCount = 0;
if (
    seedBulkIndex >= 0
    && (
        seedBulkIndex + 1 >= args.Length
        || !int.TryParse(args[seedBulkIndex + 1], out seedBulkCount)
        || seedBulkCount < 1
    )
)
{
    Console.Error.WriteLine(
        "Usage: dotnet run --project PetClinic.Web -- --seed-bulk <owner-count>"
    );
    return 1;
}

if (seedBulkCount > 0)
{
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IOwnerRepository, OwnerRepository>();
builder.Services.AddScoped<IVetRepository, VetRepository>();
builder.Services.AddScoped<IVisitRepository, VisitRepository>();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddRazorPages();
builder
    .Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (seedBulkCount > 0)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var total = await BulkSeeder.SeedAsync(db, seedBulkCount);
        Console.WriteLine(
            $"Added {seedBulkCount} owners in {stopwatch.Elapsed.TotalSeconds:F1}s. The database now has {total} owners."
        );
        return 0;
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();

app.Run();
return 0;

// Lets WebApplicationFactory<Program> in PetClinic.Tests reference the entry point.
public partial class Program;
