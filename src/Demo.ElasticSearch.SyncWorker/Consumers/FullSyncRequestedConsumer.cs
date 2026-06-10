using Demo.ElasticSearch.Contracts.Messages;
using Demo.ElasticSearch.Infrastructure.Persistence;
using Demo.ElasticSearch.Search.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Demo.ElasticSearch.SyncWorker.Consumers;

public sealed class FullSyncRequestedConsumer(
    RentalDbContext dbContext,
    IRentalSearchService searchService) : IConsumer<FullSyncRequested>
{
    public async Task Consume(ConsumeContext<FullSyncRequested> context)
    {
        var rentals = await dbContext.RentalHouses
            .Include(x => x.Occupancies)
            .ThenInclude(x => x.Occupants)
            .AsNoTracking()
            .ToListAsync(context.CancellationToken);

        var documents = rentals.Select(x => x.ToDocument()).ToList();
        await searchService.FullReindexAsync(documents, context.CancellationToken);
    }
}
