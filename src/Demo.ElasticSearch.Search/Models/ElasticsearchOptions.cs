namespace Demo.ElasticSearch.Search.Models;

public sealed class ElasticsearchOptions
{
    public const string SectionName = "Elasticsearch";
    public string Url { get; set; } = "http://localhost:9200";
    public string IndexPrefix { get; set; } = "rental-houses";
    public string ActiveAlias { get; set; } = "rental-houses-active";
}
