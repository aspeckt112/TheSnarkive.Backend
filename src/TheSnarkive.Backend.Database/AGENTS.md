# Database schema and migrations

This project owns the PostgreSQL schema: [`SnarkiveDbContext`](SnarkiveDbContext.cs), [entities](Entities), [EF Core configurations](Configurations), and [migrations](Migrations).

[`DatabaseContextFactory`](DatabaseContextFactory.cs) creates contexts for EF tooling and the one-shot migration runner in [`Program.cs`](Program.cs). Keep feature queries and business behavior in the [API slices](../TheSnarkive.Backend.Api/AGENTS.md).