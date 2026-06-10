namespace Demo.ElasticSearch.Domain.Entities;

public sealed class Occupancy
{
    public Guid Id { get; set; }
    public Guid RentalHouseId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public RentalHouse RentalHouse { get; set; } = null!;
    public List<Occupant> Occupants { get; set; } = [];
}
