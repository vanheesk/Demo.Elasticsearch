using System.Net.Http.Json;
using Demo.ElasticSearch.Contracts.Api;

namespace Demo.ElasticSearch.Web.Services;

public sealed class RentalApiClient(HttpClient httpClient)
{
    public async Task<SearchResponse> SearchAsync(string? term, bool includePii, CancellationToken cancellationToken)
    {
        var uri = $"/api/search?includePii={includePii.ToString().ToLowerInvariant()}";
        if (!string.IsNullOrWhiteSpace(term))
        {
            uri += $"&term={Uri.EscapeDataString(term)}";
        }

        return await httpClient.GetFromJsonAsync<SearchResponse>(uri, cancellationToken)
            ?? new SearchResponse([], "{}");
    }

    public async Task<IReadOnlyList<RentalHouseDto>> GetRentalsAsync(CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<IReadOnlyList<RentalHouseDto>>("/api/rentals", cancellationToken) ?? [];

    public async Task AddRentalAsync(CreateRentalRequest request, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync("/api/rentals", request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task TriggerFullSyncAsync(CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsync("/api/sync/full", null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
