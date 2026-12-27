namespace Api.Hosting;

/// <summary>Serves the built web app from wwwroot. In development Vite serves it instead and wwwroot doesn't exist.</summary>
public static class WebApp
{
    public static void UseWebAppFiles(this WebApplication app) => app.UseStaticFiles(new StaticFileOptions
    {
        // Vite puts a hash in the names under /assets, so those never change. Everything else is checked each time.
        OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl =
            ctx.Context.Request.Path.StartsWithSegments("/assets") ? "public, max-age=31536000, immutable" : "no-cache",
    });

    /// <summary>Any other page address gets the web app, which has its own routes. Unknown API addresses stay a 404.</summary>
    public static void MapWebApp(this WebApplication app)
    {
        var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!index.Exists) return;

        app.MapFallback(async ctx =>
        {
            if (ctx.Request.PathBase.HasValue || !(HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method)))
            {
                ctx.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            ctx.Response.ContentType = "text/html; charset=utf-8";
            ctx.Response.Headers.CacheControl = "no-cache";
            await ctx.Response.SendFileAsync(index);
        });
    }
}
