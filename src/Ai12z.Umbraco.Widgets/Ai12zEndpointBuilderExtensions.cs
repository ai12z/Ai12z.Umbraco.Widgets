using Microsoft.AspNetCore.Builder;

using Umbraco.Cms.Web.Common.ApplicationBuilder;

// Lives in the Umbraco.Extensions namespace so customers get the extension
// method without an extra `using` directive — matches how Umbraco's own
// UseWebsiteEndpoints / UseBackOfficeEndpoints are surfaced.
namespace Umbraco.Extensions;

/// <summary>
/// Endpoint registration helpers for the ai12z widgets package.
/// </summary>
public static class Ai12zEndpointBuilderExtensions
{
    /// <summary>
    /// Publishes the ai12z bulk-sync controller (<c>POST /ai12z/sync</c>) into
    /// Umbraco's endpoint pipeline. Call inside the <c>WithEndpoints</c>
    /// lambda — placement before <c>UseWebsiteEndpoints()</c> is what stops
    /// Umbraco's dynamic content router from intercepting the route as a
    /// content-node lookup and returning Umbraco's HTML 404 page.
    /// </summary>
    /// <example>
    /// <code>
    /// app.UseUmbraco()
    ///     .WithMiddleware(u =>
    ///     {
    ///         u.UseBackOffice();
    ///         u.UseWebsite();
    ///     })
    ///     .WithEndpoints(u =>
    ///     {
    ///         u.UseAi12z();   // ← maps POST /ai12z/sync
    ///         u.UseInstallerEndpoints();
    ///         u.UseBackOfficeEndpoints();
    ///         u.UseWebsiteEndpoints();
    ///     });
    /// </code>
    /// </example>
    /// <remarks>
    /// Implementation detail: this delegates to
    /// <see cref="ControllerEndpointRouteBuilderExtensions.MapControllers"/>,
    /// which publishes every attribute-routed controller registered as an
    /// MVC application part. <c>Ai12zComposer</c> registers the package's
    /// assembly as an application part, so the ai12z controllers are
    /// included. Calling <c>UseAi12z()</c> alongside an existing
    /// <c>MapControllers()</c> call elsewhere in the pipeline is safe —
    /// duplicate route registrations are de-duplicated by ASP.NET Core's
    /// endpoint resolver.
    /// </remarks>
    public static IUmbracoEndpointBuilderContext UseAi12z(
        this IUmbracoEndpointBuilderContext context)
    {
        context.EndpointRouteBuilder.MapControllers();
        return context;
    }
}
