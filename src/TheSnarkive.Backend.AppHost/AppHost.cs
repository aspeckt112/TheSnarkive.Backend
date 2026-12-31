using Aspire.Hosting.Dotnet;

using Microsoft.Extensions.Hosting;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);

IResourceBuilder<ParameterResource> postgresUser = builder.AddParameter("postgres-user", "postgres");
IResourceBuilder<ParameterResource> postgresPassword = builder.AddParameter("postgres-password", "snarkive-local-dev", secret: true);

IResourceBuilder<PostgresServerResource> postgres = builder
    .AddPostgres("postgres", userName: postgresUser, password: postgresPassword, port: 5432)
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
IResourceBuilder<ParameterResource> feedUrl = builder.AddParameter("patreon-rss-url", secret: true);

IResourceBuilder<DotnetProjectResource> api = builder
    .AddDotnetProject("api", "../TheSnarkive.Backend.Api/TheSnarkive.Backend.Api.csproj")
    .WithHttpEndpoint()
    .WithEndpoint("http", endpoint => endpoint.TargetHost = "127.0.0.1")
    .WithEnvironment("PatreonRss__FeedUrl", feedUrl)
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