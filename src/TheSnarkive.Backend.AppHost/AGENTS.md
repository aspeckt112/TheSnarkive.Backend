# Aspire orchestration

[`AppHost.cs`](AppHost.cs) wires PostgreSQL and the API. In development run mode it also starts the Database project as a one-shot migrator after PostgreSQL is ready. The API waits for that migrator to finish before starting in this mode.

Keep resource wiring here and migration logic in the [Database project](../TheSnarkive.Backend.Database/AGENTS.md).