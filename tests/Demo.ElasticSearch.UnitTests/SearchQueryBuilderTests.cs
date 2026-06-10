using Demo.ElasticSearch.Search.Services;

namespace Demo.ElasticSearch.UnitTests;

public sealed class SearchQueryBuilderTests
{
    [Fact]
    public void Build_IncludesMatchAll_WhenNoTermIsProvided()
    {
        var builder = new SearchQueryBuilder();
        var query = builder.Build(null, true);
        Assert.Contains("match_all", query);
    }

    [Fact]
    public void Build_ExcludesPiiFields_WhenIncludePiiFalse()
    {
        var builder = new SearchQueryBuilder();
        var query = builder.Build("amsterdam", false);
        Assert.Contains("occupancies.occupants.email", query);
        Assert.Contains("occupancies.occupants.governmentId", query);
    }

    [Fact]
    public void Build_UsesNestedOccupantQuery_WhenTermIsProvided()
    {
        var builder = new SearchQueryBuilder();
        var query = builder.Build("lotte", true);
        Assert.Contains(@"""nested""", query);
        Assert.Contains("occupancies.occupants.firstName", query);
    }
}
