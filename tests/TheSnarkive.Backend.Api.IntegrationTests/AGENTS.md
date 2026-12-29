# API integration tests

Reuse [`PostgresFixture`](PostgresFixture.cs) and [`PostgresTest`](PostgresTest.cs) for the shared, migrated PostgreSQL Testcontainers database. The collection runs serially, and `PostgresTest` resets data before each test while preserving migration history.

Use [`ApiFixture`](ApiFixture.cs) for HTTP scenarios. It defaults to `WebApplicationFactory` and hosts a native API executable instead when `SNARKIVE_NATIVE_API_PATH` is set. Service tests can use the database fixture without starting the API.