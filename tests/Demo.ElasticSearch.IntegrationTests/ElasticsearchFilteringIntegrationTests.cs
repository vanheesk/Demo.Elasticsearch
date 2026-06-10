using System.Diagnostics;
using Demo.ElasticSearch.Domain.Entities;
using Demo.ElasticSearch.Infrastructure.Persistence;
using Demo.ElasticSearch.Search.Models;
using Demo.ElasticSearch.Search.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Demo.ElasticSearch.IntegrationTests;

public sealed class ElasticsearchFilteringIntegrationTests : IAsyncLifetime
{
    private readonly string _postgresContainerName = $"rental-demo-pg-{Guid.NewGuid():N}";
    private readonly string _elasticsearchContainerName = $"rental-demo-es-{Guid.NewGuid():N}";
    private const int PostgresPort = 55432;
    private const int ElasticsearchPort = 59200;

    public async Task InitializeAsync()
    {
        RunDocker($"run -d --name {_postgresContainerName} -e POSTGRES_DB=rental_demo_test -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres -p {PostgresPort}:5432 postgres:16");
        RunDocker($"run -d --name {_elasticsearchContainerName} -e discovery.type=single-node -e xpack.security.enabled=false -p {ElasticsearchPort}:9200 docker.elastic.co/elasticsearch/elasticsearch:9.1.0");

        await WaitForPostgresAsync();
        await WaitForHttpAsync($"http://localhost:{ElasticsearchPort}");
    }

    public Task DisposeAsync()
    {
        TryRunDocker($"rm -f {_postgresContainerName}");
        TryRunDocker($"rm -f {_elasticsearchContainerName}");
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Search_WhenPiiIsExcluded_RemovesSensitiveFields()
    {
        var dbOptions = new DbContextOptionsBuilder<RentalDbContext>()
            .UseNpgsql(GetPostgresConnectionString())
            .Options;

        await using var dbContext = new RentalDbContext(dbOptions);
        await dbContext.Database.EnsureCreatedAsync();

        var rental = new RentalHouse
        {
            Id = Guid.NewGuid(),
            ListingCode = "INT-001",
            Street = "Teststraat 1",
            City = "Utrecht",
            PostalCode = "3511AA",
            Country = "Netherlands",
            MonthlyRent = 1800,
            Bedrooms = 2,
            AllowsPets = true,
            AvailableFrom = new DateOnly(2026, 7, 1),
            Occupancies =
            [
                new Occupancy
                {
                    Id = Guid.NewGuid(),
                    StartDate = new DateOnly(2026, 1, 1),
                    Occupants =
                    [
                        new Occupant
                        {
                            Id = Guid.NewGuid(),
                            FirstName = "Integration",
                            LastName = "Tenant",
                            Email = "integration.tenant@example-rentals.demo",
                            PhoneNumber = "+31-6-00001111",
                            GovernmentId = "NL-BSN-000111222"
                        }
                    ]
                }
            ]
        };

        dbContext.RentalHouses.Add(rental);
        await dbContext.SaveChangesAsync();

        var elasticUrl = $"http://localhost:{ElasticsearchPort}";
        var options = Options.Create(new ElasticsearchOptions
        {
            Url = elasticUrl,
            IndexPrefix = "rental-houses-int",
            ActiveAlias = "rental-houses-int-active"
        });

        var service = new RentalSearchService(
            new HttpClient { BaseAddress = new Uri(elasticUrl + "/") },
            new SearchQueryBuilder(),
            options,
            NullLogger<RentalSearchService>.Instance);

        await service.FullReindexAsync([rental.ToDocument()], CancellationToken.None);
        var withPii = await service.SearchAsync("Integration", true, CancellationToken.None);
        var withoutPii = await service.SearchAsync("Integration", false, CancellationToken.None);

        Assert.NotEmpty(withPii.Results);
        Assert.NotNull(withPii.Results[0].Occupancies[0].Occupants[0].Email);
        Assert.Null(withoutPii.Results[0].Occupancies[0].Occupants[0].Email);
        Assert.Null(withoutPii.Results[0].Occupancies[0].Occupants[0].GovernmentId);
    }

    private static void RunDocker(string arguments)
    {
        var (exitCode, output, error) = ExecuteDocker(arguments);
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Docker command failed: docker {arguments}{Environment.NewLine}{output}{Environment.NewLine}{error}");
        }
    }

    private static void TryRunDocker(string arguments)
    {
        ExecuteDocker(arguments);
    }

    private static (int ExitCode, string Output, string Error) ExecuteDocker(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo("docker", arguments)
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false
        }) ?? throw new InvalidOperationException("Could not start docker process.");

        process.WaitForExit();
        return (process.ExitCode, process.StandardOutput.ReadToEnd(), process.StandardError.ReadToEnd());
    }

    private static async Task WaitForHttpAsync(string url)
    {
        using var client = new HttpClient();
        for (var i = 0; i < 90; i++)
        {
            try
            {
                using var response = await client.GetAsync(url);
                if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    return;
                }
            }
            catch
            {
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException($"Container did not become ready at {url}");
    }

    private static async Task WaitForPostgresAsync()
    {
        for (var i = 0; i < 90; i++)
        {
            try
            {
                await using var connection = new NpgsqlConnection(GetPostgresConnectionString());
                await connection.OpenAsync();
                return;
            }
            catch
            {
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Postgres container did not become ready.");
    }

    private static string GetPostgresConnectionString() =>
        $"Host=localhost;Port={PostgresPort};Database=rental_demo_test;Username=postgres;Password=postgres";
}
