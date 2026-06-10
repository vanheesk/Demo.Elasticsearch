using Demo.ElasticSearch.Contracts.Messages;
using Demo.ElasticSearch.Search.Services;
using Demo.ElasticSearch.SyncWorker.Consumers;
using MassTransit;
using NSubstitute;

namespace Demo.ElasticSearch.UnitTests;

public sealed class RentalDeletedConsumerTests
{
    [Fact]
    public async Task Consume_DeletesDocumentFromElasticsearch()
    {
        var searchService = Substitute.For<IRentalSearchService>();
        var consumer = new RentalDeletedConsumer(searchService);
        var context = Substitute.For<ConsumeContext<RentalDeleted>>();
        context.Message.Returns(new RentalDeleted(Guid.Parse("18ad90eb-f86e-490f-a8cf-a0674fddfd9b")));
        context.CancellationToken.Returns(CancellationToken.None);

        await consumer.Consume(context);

        await searchService.Received(1).DeleteRentalAsync(context.Message.RentalHouseId, CancellationToken.None);
    }
}
