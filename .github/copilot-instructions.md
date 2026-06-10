# Copilot instructions for Elasticsearch rental demo

- Keep the demo architecture as **Blazor -> BFF API -> PostgreSQL + RabbitMQ + Sync Worker -> Elasticsearch**.
- Treat PostgreSQL as source of truth; never write business data directly to Elasticsearch from the UI.
- Keep PII masking behavior visible in the query pipeline (`includePii` controls source filtering).
- Prefer synthetic data in `data/rentals.json`; avoid introducing real personal data.
- Preserve Serilog query logging in search-related code so the executed query JSON stays demo-visible.
- Keep worker processing single-stream and ordered unless explicitly asked to change scaling behavior.
