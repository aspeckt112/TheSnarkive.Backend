# Database schema and migrations

This project owns the PostgreSQL schema: [`SnarkiveDbContext`](SnarkiveDbContext.cs), [entities](Entities), [EF Core configurations](Configurations), and [migrations](Migrations).

Expose mapped entities as named `DbSet` properties on `SnarkiveDbContext` and use those properties instead of `DbContext.Set<T>()`.

[`DatabaseContextFactory`](DatabaseContextFactory.cs) creates contexts for EF tooling and the one-shot migration runner in [`Program.cs`](Program.cs). Keep feature queries and business behavior in the [API slices](../TheSnarkive.Backend.Api/AGENTS.md).