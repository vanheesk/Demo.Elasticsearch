namespace Demo.ElasticSearch.Contracts.Api;

public sealed record OccupantDto(
    Guid Id,
    string FirstName,
    string LastName,
    string? Email,
    string? PhoneNumber,
    string? GovernmentId);

public sealed record OccupancyDto(
    Guid Id,
    DateOnly StartDate,
    DateOnly? EndDate,
    IReadOnlyList<OccupantDto> Occupants);

public sealed record RentalHouseDto(
    Guid Id,
    string ListingCode,
    string Street,
    string City,
    string PostalCode,
    string Country,
    decimal MonthlyRent,
    int Bedrooms,
    bool AllowsPets,
    DateOnly AvailableFrom,
    IReadOnlyList<OccupancyDto> Occupancies);

public sealed record CreateRentalRequest(
    string ListingCode,
    string Street,
    string City,
    string PostalCode,
    string Country,
    decimal MonthlyRent,
    int Bedrooms,
    bool AllowsPets,
    DateOnly AvailableFrom,
    IReadOnlyList<CreateOccupancyRequest> Occupancies);

public sealed record CreateOccupancyRequest(
    DateOnly StartDate,
    DateOnly? EndDate,
    IReadOnlyList<CreateOccupantRequest> Occupants);

public sealed record CreateOccupantRequest(
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    string GovernmentId);

public sealed record SearchResponse(
    IReadOnlyList<RentalHouseDto> Results,
    string ExecutedQuery);
