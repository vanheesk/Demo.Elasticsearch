using Demo.ElasticSearch.Infrastructure.Persistence;
using Demo.ElasticSearch.Search.Services;
using Microsoft.EntityFrameworkCore;

namespace Demo.ElasticSearch.SyncWorker;

public sealed class SyncStartupService(IServiceProvider serviceProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
        var searchService = scope.ServiceProvider.GetRequiredService<IRentalSearchService>();
        await dbContext.Database.EnsureCreatedAsync(stoppingToken);
        var rentals = await dbContext.RentalHouses
            .Include(x => x.Occupancies)
            .ThenInclude(x => x.Occupants)
            .AsNoTracking()
            .ToListAsync(stoppingToken);
        await searchService.FullReindexAsync(rentals.Select(x => x.ToDocument()).ToList(), stoppingToken);
    }
}
