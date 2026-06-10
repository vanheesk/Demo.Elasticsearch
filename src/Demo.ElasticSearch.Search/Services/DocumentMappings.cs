using Demo.ElasticSearch.Contracts.Api;
using Demo.ElasticSearch.Domain.Entities;
using Demo.ElasticSearch.Search.Models;

namespace Demo.ElasticSearch.Search.Services;

public static class DocumentMappings
{
    public static RentalHouseDocument ToDocument(this RentalHouse rentalHouse) =>
        new()
        {
            Id = rentalHouse.Id,
            ListingCode = rentalHouse.ListingCode,
            Street = rentalHouse.Street,
            City = rentalHouse.City,
            PostalCode = rentalHouse.PostalCode,
            Country = rentalHouse.Country,
            MonthlyRent = rentalHouse.MonthlyRent,
            Bedrooms = rentalHouse.Bedrooms,
            AllowsPets = rentalHouse.AllowsPets,
            AvailableFrom = rentalHouse.AvailableFrom,
            Occupancies = rentalHouse.Occupancies.Select(occupancy => new OccupancyDocument
            {
                Id = occupancy.Id,
                StartDate = occupancy.StartDate,
                EndDate = occupancy.EndDate,
                Occupants = occupancy.Occupants.Select(occupant => new OccupantDocument
                {
                    Id = occupant.Id,
                    FirstName = occupant.FirstName,
                    LastName = occupant.LastName,
                    Email = occupant.Email,
                    PhoneNumber = occupant.PhoneNumber,
                    GovernmentId = occupant.GovernmentId
                }).ToList()
            }).ToList()
        };

    public static RentalHouseDto ToDto(this RentalHouseDocument document) =>
        new(
            document.Id,
            document.ListingCode,
            document.Street,
            document.City,
            document.PostalCode,
            document.Country,
            document.MonthlyRent,
            document.Bedrooms,
            document.AllowsPets,
            document.AvailableFrom,
            document.Occupancies.Select(occupancy => new OccupancyDto(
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
}
