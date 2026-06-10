namespace Demo.ElasticSearch.Domain.Entities;

public sealed class Occupant
{
    public Guid Id { get; set; }
    public Guid OccupancyId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string GovernmentId { get; set; } = string.Empty;
    public Occupancy Occupancy { get; set; } = null!;
}
