namespace TheSnarkive.Backend.Api.Filters;

internal sealed class NoStoreMetadata;

internal static class NoStoreHeaders
{
    internal static IApplicationBuilder UseNoStoreHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (context.GetEndpoint()?.Metadata.GetMetadata<NoStoreMetadata>() is not null)
            {
                context.Response.Headers.CacheControl = "no-store";
            }

            await next(context);
        });
}