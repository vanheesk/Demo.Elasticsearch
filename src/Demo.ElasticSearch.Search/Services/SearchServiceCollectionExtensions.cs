using Demo.ElasticSearch.Search.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Demo.ElasticSearch.Search.Services;

public static class SearchServiceCollectionExtensions
{
    public static IServiceCollection AddSearch(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ElasticsearchOptions>(configuration.GetSection(ElasticsearchOptions.SectionName));
        services.AddHttpClient<IRentalSearchService, RentalSearchService>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ElasticsearchOptions>>().Value;
            client.BaseAddress = new Uri(options.Url.TrimEnd('/') + "/");
        });
        services.AddSingleton<SearchQueryBuilder>();
        return services;
    }
}
