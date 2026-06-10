using System.Text.Json.Nodes;

namespace Demo.ElasticSearch.Search.Services;

public sealed class SearchQueryBuilder
{
    public string Build(string? term, bool includePii)
    {
        JsonNode queryNode;
        if (string.IsNullOrWhiteSpace(term))
        {
            queryNode = new JsonObject { ["match_all"] = new JsonObject() };
        }
        else
        {
            queryNode = new JsonObject
            {
                ["bool"] = new JsonObject
                {
                    ["minimum_should_match"] = 1,
                    ["should"] = new JsonArray(
                        new JsonObject
                        {
                            ["multi_match"] = new JsonObject
                            {
                                ["query"] = term,
                                ["fields"] = new JsonArray(
                                    "listingCode",
                                    "street",
                                    "city",
                                    "country")
                            }
                        },
                        new JsonObject
                        {
                            ["nested"] = new JsonObject
                            {
                                ["path"] = "occupancies",
                                ["query"] = new JsonObject
                                {
                                    ["nested"] = new JsonObject
                                    {
                                        ["path"] = "occupancies.occupants",
                                        ["query"] = new JsonObject
                                        {
                                            ["multi_match"] = new JsonObject
                                            {
                                                ["query"] = term,
                                                ["fields"] = new JsonArray(
                                                    "occupancies.occupants.firstName",
                                                    "occupancies.occupants.lastName")
                                            }
                                        }
                                    }
                                }
                            }
                        })
                }
            };
        }

        var root = new JsonObject
        {
            ["query"] = queryNode
        };

        if (!includePii)
        {
            root["_source"] = new JsonObject
            {
                ["excludes"] = new JsonArray(
                    "occupancies.occupants.email",
                    "occupancies.occupants.phoneNumber",
                    "occupancies.occupants.governmentId")
            };
        }

        return root.ToJsonString();
    }
}
