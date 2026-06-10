using Demo.ElasticSearch.Contracts.Api;
using Demo.ElasticSearch.Search.Models;

namespace Demo.ElasticSearch.Search.Services;

public interface IRentalSearchService
{
    Task<SearchResponse> SearchAsync(string? term, bool includePii, CancellationToken cancellationToken);
    Task IndexRentalAsync(RentalHouseDocument document, CancellationToken cancellationToken);
    Task DeleteRentalAsync(Guid rentalId, CancellationToken cancellationToken);
    Task FullReindexAsync(IReadOnlyCollection<RentalHouseDocument> documents, CancellationToken cancellationToken);
}
