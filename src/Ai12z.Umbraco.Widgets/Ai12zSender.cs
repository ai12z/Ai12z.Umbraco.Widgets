using System.Net.Http.Json;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets;

public interface IAi12zSender
{
    Task SendAsync(Ai12zPayload payload, CancellationToken cancellationToken = default);
}

/// <summary>
/// POSTs <see cref="Ai12zPayload"/> instances to the ai12z connector
/// ingestion endpoint with bounded retry. Mirrors the Kentico
/// <c>Ai12zSender</c> so behavior (retry curve, header shape, log format)
/// matches across connectors.
/// </summary>
public class Ai12zSender : IAi12zSender
{
    private readonly HttpClient _httpClient;
    private readonly IOptionsSnapshot<Ai12zSyncOptions> _optionsSnapshot;
    private readonly ILogger<Ai12zSender> _logger;

    public Ai12zSender(
        HttpClient httpClient,
        IOptionsSnapshot<Ai12zSyncOptions> options,
        ILogger<Ai12zSender> logger)
    {
        _httpClient = httpClient;
        _optionsSnapshot = options;
        _logger = logger;
    }

    public async Task SendAsync(Ai12zPayload payload, CancellationToken cancellationToken = default)
    {
        var options = _optionsSnapshot.Value;

        if (string.IsNullOrWhiteSpace(options.Endpoint))
        {
            _logger.LogWarning(
                "ai12z sync send skipped: Ai12z:Sync:Endpoint is not configured");
            return;
        }

        for (int attempt = 0; attempt <= options.MaxRetries; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, options.Endpoint);
                if (!string.IsNullOrWhiteSpace(options.ConnectorApiKey))
                {
                    request.Headers.Add("x-api-key", options.ConnectorApiKey);
                }
                request.Content = JsonContent.Create(payload);

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                response.EnsureSuccessStatusCode();

                _logger.LogInformation(
                    "ai12z sync sent: {ContentType} {Id} (culture={Culture})",
                    payload.ContentType, payload.Id, payload.Culture);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (attempt < options.MaxRetries)
            {
                _logger.LogWarning(
                    ex,
                    "ai12z sync attempt {Attempt}/{MaxRetries} failed for {Id}, retrying",
                    attempt + 1, options.MaxRetries, payload.Id);

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "ai12z sync failed after {MaxRetries} retries: {ContentType} {Id}",
                    options.MaxRetries, payload.ContentType, payload.Id);
            }
        }
    }
}
