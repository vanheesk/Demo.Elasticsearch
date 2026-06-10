# Agent notes

This repository demonstrates Elasticsearch indexing/search for rental houses with occupant history and PII controls.

## High-level rules
- Blazor frontend only communicates with the BFF API.
- BFF writes to Postgres and publishes events.
- Sync Worker is the only component that performs index synchronization and blue/green alias swaps.
- Elasticsearch queries should be logged through Serilog for demo transparency.

## Development focus
- Keep domain terminology consistent (`RentalHouse`, `Occupancy`, `Occupant`).
- Ensure both "all data" and "PII excluded" searches remain functional.
