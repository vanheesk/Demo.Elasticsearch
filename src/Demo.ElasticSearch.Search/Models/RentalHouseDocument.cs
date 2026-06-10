namespace Demo.ElasticSearch.Search.Models;

public sealed class RentalHouseDocument
{
    public Guid Id { get; set; }
    public string ListingCode { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public decimal MonthlyRent { get; set; }
    public int Bedrooms { get; set; }
    public bool AllowsPets { get; set; }
    public DateOnly AvailableFrom { get; set; }
    public List<OccupancyDocument> Occupancies { get; set; } = [];
}

public sealed class OccupancyDocument
{
    public Guid Id { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public List<OccupantDocument> Occupants { get; set; } = [];
}

public sealed class OccupantDocument
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? GovernmentId { get; set; }
}
