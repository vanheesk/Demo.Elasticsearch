using Demo.ElasticSearch.Contracts.Messages;
using Demo.ElasticSearch.Search.Services;
using MassTransit;

namespace Demo.ElasticSearch.SyncWorker.Consumers;

public sealed class RentalDeletedConsumer(IRentalSearchService searchService) : IConsumer<RentalDeleted>
{
    public async Task Consume(ConsumeContext<RentalDeleted> context) =>
        await searchService.DeleteRentalAsync(context.Message.RentalHouseId, context.CancellationToken);
}
