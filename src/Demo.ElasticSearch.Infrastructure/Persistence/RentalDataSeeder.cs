using System.Text.Json;
using Demo.ElasticSearch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Demo.ElasticSearch.Infrastructure.Persistence;

public sealed class RentalDataSeeder(
    RentalDbContext dbContext,
    ILogger<RentalDataSeeder> logger)
{
    private static readonly JsonSerializerOptions SeedSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task SeedAsync(string datasetPath, CancellationToken cancellationToken)
    {
        if (await dbContext.RentalHouses.AnyAsync(cancellationToken))
        {
            return;
        }

        if (!File.Exists(datasetPath))
        {
            throw new FileNotFoundException($"Seed dataset file not found: {datasetPath}");
        }

        await using var stream = File.OpenRead(datasetPath);
        var rentals = await JsonSerializer.DeserializeAsync<List<RentalSeedModel>>(stream, SeedSerializerOptions, cancellationToken)
            ?? throw new InvalidOperationException("Dataset file is empty or invalid.");

        foreach (var seedRental in rentals)
        {
            var rental = new RentalHouse
            {
                Id = Guid.NewGuid(),
                ListingCode = seedRental.ListingCode,
                Street = seedRental.Street,
                City = seedRental.City,
                PostalCode = seedRental.PostalCode,
                Country = seedRental.Country,
                MonthlyRent = seedRental.MonthlyRent,
                Bedrooms = seedRental.Bedrooms,
                AllowsPets = seedRental.AllowsPets,
                AvailableFrom = seedRental.AvailableFrom
            };

            foreach (var seedOccupancy in seedRental.Occupancies)
            {
                var occupancy = new Occupancy
                {
                    Id = Guid.NewGuid(),
                    RentalHouseId = rental.Id,
                    StartDate = seedOccupancy.StartDate,
                    EndDate = seedOccupancy.EndDate
                };

                foreach (var seedOccupant in seedOccupancy.Occupants)
                {
                    occupancy.Occupants.Add(new Occupant
                    {
                        Id = Guid.NewGuid(),
                        OccupancyId = occupancy.Id,
                        FirstName = seedOccupant.FirstName,
                        LastName = seedOccupant.LastName,
                        Email = seedOccupant.Email,
                        PhoneNumber = seedOccupant.PhoneNumber,
                        GovernmentId = seedOccupant.GovernmentId
                    });
                }

                rental.Occupancies.Add(occupancy);
            }

            dbContext.RentalHouses.Add(rental);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {RentalCount} rental houses from {DatasetPath}", rentals.Count, datasetPath);
    }
}
