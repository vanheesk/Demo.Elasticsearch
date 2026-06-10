namespace Demo.ElasticSearch.Contracts.Messages;

public sealed record RentalUpserted(Guid RentalHouseId);
public sealed record RentalDeleted(Guid RentalHouseId);
public sealed record FullSyncRequested(DateTime RequestedAtUtc, string RequestedBy);
