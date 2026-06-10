using Demo.ElasticSearch.Contracts.Messages;
using Demo.ElasticSearch.Infrastructure.Persistence;
using Demo.ElasticSearch.Search.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Demo.ElasticSearch.SyncWorker.Consumers;

public sealed class RentalUpsertedConsumer(
    RentalDbContext dbContext,
    IRentalSearchService searchService) : IConsumer<RentalUpserted>
{
    public async Task Consume(ConsumeContext<RentalUpserted> context)
    {
        var rental = await dbContext.RentalHouses
            .Include(x => x.Occupancies)
            .ThenInclude(x => x.Occupants)
            .FirstOrDefaultAsync(x => x.Id == context.Message.RentalHouseId, context.CancellationToken);

        if (rental is null)
        {
            return;
        }

        await searchService.IndexRentalAsync(rental.ToDocument(), context.CancellationToken);
    }
}
