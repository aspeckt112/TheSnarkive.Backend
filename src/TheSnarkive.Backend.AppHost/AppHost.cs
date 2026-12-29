using Aspire.Hosting.Dotnet;

using Microsoft.Extensions.Hosting;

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

IResourceBuilder<PostgresDatabaseResource> database = postgres.AddDatabase("thesnarkive");

IResourceBuilder<DotnetProjectResource> api = builder
    .AddDotnetProject("api", "../TheSnarkive.Backend.Api/TheSnarkive.Backend.Api.csproj")
    .WithHttpEndpoint()
    .WithReference(database)
    .WaitFor(database);

if (builder.ExecutionContext.IsRunMode && builder.Environment.IsDevelopment())
{
    IResourceBuilder<DotnetProjectResource> migrations = builder
        .AddDotnetProject("migrations", "../TheSnarkive.Backend.Database/TheSnarkive.Backend.Database.csproj")
        .WithReference(database)
        .WaitFor(database);

    _ = api.WaitForCompletion(migrations);
}

await builder.Build().RunAsync();