using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Demo.ElasticSearch.Contracts.Api;
using Demo.ElasticSearch.Search.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Demo.ElasticSearch.Search.Services;

public sealed class RentalSearchService(
    HttpClient httpClient,
    SearchQueryBuilder queryBuilder,
    IOptions<ElasticsearchOptions> options,
    ILogger<RentalSearchService> logger) : IRentalSearchService
{
    private readonly ElasticsearchOptions _options = options.Value;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<SearchResponse> SearchAsync(string? term, bool includePii, CancellationToken cancellationToken)
    {
        var query = queryBuilder.Build(term, includePii);
        logger.LogInformation("Elasticsearch query: {QueryJson}", query);

        var request = new HttpRequestMessage(HttpMethod.Post, $"{_options.ActiveAlias}/_search")
        {
            Content = new StringContent(query, Encoding.UTF8, "application/json")
        };

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            logger.LogWarning(
                "Search alias '{Alias}' does not exist yet; returning empty results until the sync worker has built the index.",
                _options.ActiveAlias);
            return new SearchResponse([], query);
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var searchResponse = await JsonSerializer.DeserializeAsync<ElasticSearchResponse>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("Unexpected empty search response.");

        var results = searchResponse.Hits.Hits
            .Select(hit => hit.Source.ToDto())
            .ToList();

        return new SearchResponse(results, query);
    }

    public async Task IndexRentalAsync(RentalHouseDocument document, CancellationToken cancellationToken)
    {
        await EnsureActiveAliasExists(cancellationToken);
        using var response = await httpClient.PutAsJsonAsync(
            $"{_options.ActiveAlias}/_doc/{document.Id}?refresh=wait_for",
            document,
            JsonOptions,
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteRentalAsync(Guid rentalId, CancellationToken cancellationToken)
    {
        await EnsureActiveAliasExists(cancellationToken);
        using var response = await httpClient.DeleteAsync($"{_options.ActiveAlias}/_doc/{rentalId}?refresh=wait_for", cancellationToken);
        if (response.StatusCode != System.Net.HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    public async Task FullReindexAsync(IReadOnlyCollection<RentalHouseDocument> documents, CancellationToken cancellationToken)
    {
        var newIndexName = $"{_options.IndexPrefix}-{DateTime.UtcNow:yyyyMMddHHmmss}";
        await CreateIndexAsync(newIndexName, cancellationToken);
        await BulkIndexAsync(newIndexName, documents, cancellationToken);
        var previousIndices = await GetAliasIndicesAsync(cancellationToken);
        await SwapAliasAsync(newIndexName, previousIndices, cancellationToken);
    }

    private async Task EnsureActiveAliasExists(CancellationToken cancellationToken)
    {
        var activeIndices = await GetAliasIndicesAsync(cancellationToken);
        if (activeIndices.Count > 0)
        {
            return;
        }

        await FullReindexAsync([], cancellationToken);
    }

    private async Task CreateIndexAsync(string indexName, CancellationToken cancellationToken)
    {
        var mappingJson = """
            {
              "mappings": {
                "properties": {
                  "listingCode": { "type": "keyword" },
                  "street": { "type": "text" },
                  "city": { "type": "text" },
                  "postalCode": { "type": "keyword" },
                  "country": { "type": "text" },
                  "monthlyRent": { "type": "float" },
                  "bedrooms": { "type": "integer" },
                  "allowsPets": { "type": "boolean" },
                  "availableFrom": { "type": "date" },
                  "occupancies": {
                    "type": "nested",
                    "properties": {
                      "startDate": { "type": "date" },
                      "endDate": { "type": "date" },
                      "occupants": {
                        "type": "nested",
                        "properties": {
                          "firstName": { "type": "text" },
                          "lastName": { "type": "text" },
                          "email": { "type": "keyword" },
                          "phoneNumber": { "type": "keyword" },
                          "governmentId": { "type": "keyword" }
                        }
                      }
                    }
                  }
                }
              }
            }
            """;

        using var response = await httpClient.PutAsync(
            indexName,
            new StringContent(mappingJson, Encoding.UTF8, "application/json"),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task BulkIndexAsync(string indexName, IReadOnlyCollection<RentalHouseDocument> documents, CancellationToken cancellationToken)
    {
        if (documents.Count == 0)
        {
            return;
        }

        var bulkBuilder = new StringBuilder();
        foreach (var document in documents)
        {
            bulkBuilder.AppendLine($@"{{""index"":{{""_index"":""{indexName}"",""_id"":""{document.Id}""}}}}");
            bulkBuilder.AppendLine(JsonSerializer.Serialize(document, JsonOptions));
        }

        using var response = await httpClient.PostAsync(
            "_bulk?refresh=wait_for",
            new StringContent(bulkBuilder.ToString(), Encoding.UTF8, "application/x-ndjson"),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private async Task<List<string>> GetAliasIndicesAsync(CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"_alias/{_options.ActiveAlias}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        using var document = JsonDocument.Parse(responseBody);
        return document.RootElement.EnumerateObject().Select(x => x.Name).ToList();
    }

    private async Task SwapAliasAsync(string newIndexName, IReadOnlyCollection<string> previousIndices, CancellationToken cancellationToken)
    {
        var actions = new List<object>();
        actions.Add(new { add = new { index = newIndexName, alias = _options.ActiveAlias } });

        foreach (var oldIndex in previousIndices)
        {
            actions.Add(new { remove = new { index = oldIndex, alias = _options.ActiveAlias } });
        }

        var payload = JsonSerializer.Serialize(new { actions });
        using var response = await httpClient.PostAsync(
            "_aliases",
            new StringContent(payload, Encoding.UTF8, "application/json"),
            cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    private sealed record ElasticSearchResponse(ElasticHits Hits);
    private sealed record ElasticHits(IReadOnlyList<ElasticHit> Hits);
    private sealed class ElasticHit
    {
        [JsonPropertyName("_source")]
        public RentalHouseDocument Source { get; init; } = new();
    }
}
