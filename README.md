# Demo.ElasticSearch

End-to-end rental-house demo using **.NET 10**, **Blazor WebAssembly**, **BFF API**, **PostgreSQL (EF Core)**, **RabbitMQ + MassTransit**, and **Elasticsearch** with blue/green indexing.

## Architecture

`Blazor Web -> BFF API -> Postgres (source of truth)`  
`BFF API -> RabbitMQ -> Sync Worker -> Elasticsearch (search index)`

## Features

- File-based seed data (`data/rentals.json`) with synthetic PII fields.
- Search scenarios:
  - query returning full data (`includePii=true`)
  - query excluding PII (`includePii=false`) via Elasticsearch `_source` excludes
- Full sync trigger (`POST /api/sync/full`) with alias-based blue/green reindex.
- Serilog logging including executed Elasticsearch query JSON.
- Unit tests (xUnit + NSubstitute) and integration tests that start real Docker containers.

## Run with Docker

```powershell
docker compose up --build
```

Services:

- Web UI: http://localhost:8080
- BFF API: http://localhost:8081
- Elasticsearch: http://localhost:9200
- Kibana: http://localhost:5601
- RabbitMQ Management: http://localhost:15672 (guest/guest)

## Useful demo calls

```powershell
curl "http://localhost:8081/api/search?includePii=true"
curl "http://localhost:8081/api/search?includePii=false"
curl -X POST "http://localhost:8081/api/sync/full"
```

## Test

```powershell
dotnet test Demo.ElasticSearch.slnx
```