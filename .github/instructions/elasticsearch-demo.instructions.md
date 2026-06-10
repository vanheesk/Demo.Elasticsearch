---
applyTo: "src/**/*,tests/**/*,data/**/*"
---

When changing this demo:

1. Preserve the end-to-end flow through RabbitMQ and the sync worker.
2. Keep data-seeding file-driven (`data/rentals.json`) and include synthetic PII fields.
3. Keep at least two search modes:
   - full result data
   - PII-excluded result data
4. Maintain integration-test coverage for Elasticsearch behavior via Docker containers.
