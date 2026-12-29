# API unit tests

Use xUnit v3 to test endpoint outcome mapping and route metadata without starting PostgreSQL. Follow [`ExampleItemEndpointsTests`](Features/ExampleItems/ExampleItemEndpointsTests.cs) for both patterns.

Put HTTP and persistence scenarios in the [integration test project](../TheSnarkive.Backend.Api.IntegrationTests/AGENTS.md).