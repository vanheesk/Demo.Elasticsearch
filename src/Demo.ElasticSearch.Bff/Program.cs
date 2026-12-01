using Demo.ElasticSearch.Contracts.Api;
using Demo.ElasticSearch.Contracts.Messages;
using Demo.ElasticSearch.Domain.Entities;
using Demo.ElasticSearch.Infrastructure.Persistence;
using Demo.ElasticSearch.Search.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, _, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddSearch(builder.Configuration);
builder.Services.AddMassTransit(configurator =>
{
    configurator.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration.GetConnectionString("RabbitMq"));
        cfg.ConfigureEndpoints(context);
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("web", policy => policy
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithOrigins(builder.Configuration.GetValue<string>("WebOrigin") ?? "http://localhost:8080"));
});

builder.Services.AddOpenApi();

var app = builder.Build();
app.MapOpenApi();
app.UseCors("web");

await EnsureDatabaseAndSeed(app);

app.MapGet("/api/rentals", async (RentalDbContext dbContext, CancellationToken cancellationToken) =>
{
    var rentals = await dbContext.RentalHouses
        .Include(x => x.Occupancies)
        .ThenInclude(x => x.Occupants)
        .AsNoTracking()
        .ToListAsync(cancellationToken);

    return Results.Ok(rentals.Select(MapToDto).ToList());
});

app.MapGet("/api/rentals/{id:guid}", async (Guid id, RentalDbContext dbContext, CancellationToken cancellationToken) =>
{
    var rental = await dbContext.RentalHouses
        .Include(x => x.Occupancies)
        .ThenInclude(x => x.Occupants)
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    return rental is null ? Results.NotFound() : Results.Ok(MapToDto(rental));
});

app.MapPost("/api/rentals", async (CreateRentalRequest request, RentalDbContext dbContext, IBus bus, CancellationToken cancellationToken) =>
{
    if (await dbContext.RentalHouses.AnyAsync(x => x.ListingCode == request.ListingCode, cancellationToken))
    {
        return Results.Conflict(new { message = $"A rental with listing code '{request.ListingCode}' already exists." });
    }

    var rental = new RentalHouse
    {
        Id = Guid.NewGuid(),
        ListingCode = request.ListingCode,
        Street = request.Street,
        City = request.City,
        PostalCode = request.PostalCode,
        Country = request.Country,
        MonthlyRent = request.MonthlyRent,
        Bedrooms = request.Bedrooms,
        AllowsPets = request.AllowsPets,
        AvailableFrom = request.AvailableFrom,
        Occupancies = request.Occupancies.Select(occupancyRequest => new Occupancy
        {
            Id = Guid.NewGuid(),
            StartDate = occupancyRequest.StartDate,
            EndDate = occupancyRequest.EndDate,
            Occupants = occupancyRequest.Occupants.Select(occupantRequest => new Occupant
            {
                Id = Guid.NewGuid(),
                FirstName = occupantRequest.FirstName,
                LastName = occupantRequest.LastName,
                Email = occupantRequest.Email,
                PhoneNumber = occupantRequest.PhoneNumber,
                GovernmentId = occupantRequest.GovernmentId
            }).ToList()
        }).ToList()
    };

    dbContext.RentalHouses.Add(rental);
    await dbContext.SaveChangesAsync(cancellationToken);
    await bus.Publish(new RentalUpserted(rental.Id), cancellationToken);
    return Results.Created($"/api/rentals/{rental.Id}", MapToDto(rental));
});

app.MapDelete("/api/rentals/{id:guid}", async (Guid id, RentalDbContext dbContext, IBus bus, CancellationToken cancellationToken) =>
{
    var rental = await dbContext.RentalHouses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    if (rental is null)
    {
        return Results.NotFound();
    }

    dbContext.RentalHouses.Remove(rental);
    await dbContext.SaveChangesAsync(cancellationToken);
    await bus.Publish(new RentalDeleted(id), cancellationToken);
    return Results.NoContent();
});

app.MapGet("/api/search", async (string? term, bool includePii, IRentalSearchService searchService, CancellationToken cancellationToken) =>
{
    var response = await searchService.SearchAsync(term, includePii, cancellationToken);
    return Results.Ok(response);
});

app.MapPost("/api/sync/full", async (IBus bus, CancellationToken cancellationToken) =>
{
    await bus.Publish(new FullSyncRequested(DateTime.UtcNow, "manual-api-trigger"), cancellationToken);
    return Results.Accepted();
});

app.Run();

static RentalHouseDto MapToDto(RentalHouse rental) =>
    new(
        rental.Id,
        rental.ListingCode,
        rental.Street,
        rental.City,
        rental.PostalCode,
        rental.Country,
        rental.MonthlyRent,
        rental.Bedrooms,
        rental.AllowsPets,
        rental.AvailableFrom,
        rental.Occupancies.Select(occupancy => new OccupancyDto(
            occupancy.Id,
            occupancy.StartDate,
            occupancy.EndDate,
            occupancy.Occupants.Select(occupant => new OccupantDto(
                occupant.Id,
                occupant.FirstName,
                occupant.LastName,
                occupant.Email,
                occupant.PhoneNumber,
                occupant.GovernmentId)).ToList())).ToList());

static async Task EnsureDatabaseAndSeed(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<RentalDataSeeder>();
    var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

    await dbContext.Database.EnsureCreatedAsync();
    var datasetPath = configuration["SeedDataPath"] ?? Path.Combine(AppContext.BaseDirectory, "data", "rentals.json");
    await seeder.SeedAsync(datasetPath, CancellationToken.None);
}
