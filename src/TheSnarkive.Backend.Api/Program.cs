using Microsoft.EntityFrameworkCore;

using TheSnarkive.Backend.Api;
using TheSnarkive.Backend.Api.Filters;
using TheSnarkive.Backend.Api.Features.RawEpisodes;
using TheSnarkive.Backend.Database;

WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(args);

_ = builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default));

_ = builder.Services.AddProblemDetails();
_ = builder.Services.AddValidation();

_ = builder.Services.AddDbContext<SnarkiveDbContext>((provider, options) =>
{
    IConfiguration configuration = provider.GetRequiredService<IConfiguration>();

    string connectionString =
        configuration.GetConnectionString("thesnarkive") ??
        throw new InvalidOperationException("The thesnarkive connection string is required.");

    _ = options.UseNpgsql(connectionString);
});

builder.Services.AddRawEpisodes();

WebApplication app = builder.Build();

_ = app.UseExceptionHandler();
_ = app.UseNoStoreHeaders();
app.MapRawEpisodes();

await app.RunAsync();

/// <summary>Exposes the API entry point to integration tests.</summary>
public partial class Program;