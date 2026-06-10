namespace Demo.ElasticSearch.Infrastructure.Persistence;

public sealed record RentalSeedModel(
    string ListingCode,
    string Street,
    string City,
    string PostalCode,
    string Country,
    decimal MonthlyRent,
    int Bedrooms,
    bool AllowsPets,
    DateOnly AvailableFrom,
    IReadOnlyList<OccupancySeedModel> Occupancies);

public sealed record OccupancySeedModel(
    DateOnly StartDate,
    DateOnly? EndDate,
    IReadOnlyList<OccupantSeedModel> Occupants);

public sealed record OccupantSeedModel(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string GovernmentId);
