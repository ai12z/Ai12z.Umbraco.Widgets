using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets;

/// <summary>
/// MVC controller exposing <c>POST /ai12z/sync</c>. Implemented as a
/// controller (not a Minimal API <c>MapPost</c>) so it is auto-discovered
/// by <c>MapControllers()</c> on the host. <see cref="Ai12zComposer"/>
/// registers the assembly as an MVC application part automatically; the
/// host still needs <c>MapControllers()</c> inside its
/// <c>WithEndpoints</c> lambda to publish the route as an endpoint.
/// </summary>
[ApiController]
[Route("ai12z")]
public class Ai12zSyncController : ControllerBase
{
    private readonly IOptionsSnapshot<Ai12zSyncOptions> _optionsAccessor;
    private readonly IAi12zSyncService _syncService;

    public Ai12zSyncController(
        IOptionsSnapshot<Ai12zSyncOptions> optionsAccessor,
        IAi12zSyncService syncService)
    {
        _optionsAccessor = optionsAccessor;
        _syncService = syncService;
    }

    /// <summary>
    /// POST /ai12z/sync. Authenticated via <c>x-api-key</c> against
    /// <see cref="Ai12zSyncOptions.ConnectorApiKey"/>.
    /// Optional JSON body:
    /// <c>{ "includeUrlPatterns": "...", "excludeUrlPatterns": "..." }</c>.
    /// </summary>
    [HttpPost("sync")]
    public async Task<IActionResult> SyncAsync(CancellationToken cancellationToken)
    {
        var options = _optionsAccessor.Value;

        // Unconfigured package looks identical to "older NuGet without
        // /ai12z/sync" so the portal's tryNugetBulkSync falls through to the
        // Delivery API path instead of treating an unconfigured install as a
        // hard auth failure.
        if (string.IsNullOrEmpty(options.ConnectorApiKey) && string.IsNullOrEmpty(options.Endpoint))
        {
            return NotFound();
        }

        if (!options.Enabled)
        {
            return BadRequest(new { error = "ai12z sync is disabled" });
        }

        if (string.IsNullOrEmpty(options.ConnectorApiKey))
        {
            // Refuse to authenticate against an empty configured key —
            // otherwise an attacker who guesses we forgot to set it could
            // pass an empty header and trigger a sync.
            return Unauthorized();
        }

        string? apiKey = Request.Headers["x-api-key"].FirstOrDefault();
        if (string.IsNullOrEmpty(apiKey) || !FixedTimeEquals(apiKey, options.ConnectorApiKey))
        {
            return Unauthorized();
        }

        Ai12zSyncFilter? filter = null;
        if (Request.ContentLength is > 0)
        {
            try
            {
                filter = await Request.ReadFromJsonAsync<Ai12zSyncFilter>(cancellationToken);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = $"Invalid request body: {ex.Message}" });
            }
        }

        var result = await _syncService.SyncAllAsync(filter, cancellationToken);
        return Ok(result);
    }

    private static bool FixedTimeEquals(string provided, string expected)
    {
        // CryptographicOperations.FixedTimeEquals requires equal-length
        // spans. Allocate equal-length comparands so length differences
        // can't short-circuit, then verify true length equality at the end.
        byte[] providedBytes = Encoding.UTF8.GetBytes(provided);
        byte[] expectedBytes = Encoding.UTF8.GetBytes(expected);

        int length = Math.Max(providedBytes.Length, expectedBytes.Length);
        byte[] providedPadded = new byte[length];
        byte[] expectedPadded = new byte[length];
        Buffer.BlockCopy(providedBytes, 0, providedPadded, 0, providedBytes.Length);
        Buffer.BlockCopy(expectedBytes, 0, expectedPadded, 0, expectedBytes.Length);

        bool equal = CryptographicOperations.FixedTimeEquals(providedPadded, expectedPadded);
        return equal && providedBytes.Length == expectedBytes.Length;
    }
}
