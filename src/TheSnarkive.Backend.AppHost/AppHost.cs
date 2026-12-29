IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

IResourceBuilder<PostgresServerResource> postgres = builder.AddPostgres("postgres", port: 5432)
    .WithContainerName("thesnarkive-postgres")
    .WithImageTag("19")
    .WithDataVolume("thesnarkive-postgres-data")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithEndpoint("tcp", endpoint =>
    {
        endpoint.IsProxied = false;
        endpoint.TargetHost = "127.0.0.1";
    });

postgres.AddDatabase("thesnarkive");

builder.Build().Run();