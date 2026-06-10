namespace Demo.ElasticSearch.Domain.Entities;

public sealed class RentalHouse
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
    public List<Occupancy> Occupancies { get; set; } = [];
}
