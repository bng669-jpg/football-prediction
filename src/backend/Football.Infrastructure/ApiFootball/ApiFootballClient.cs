using System.Net;
using System.Text.Json;
using Football.Infrastructure.ApiFootball.Dtos;
using Microsoft.Extensions.Logging;

namespace Football.Infrastructure.ApiFootball;

public sealed class ApiFootballClient : IApiFootballClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpClient _http;
    private readonly ILogger<ApiFootballClient> _logger;

    public ApiFootballClient(HttpClient http, ILogger<ApiFootballClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<ApiFootballEnvelope<FixtureDto>> GetFixturesAsync(
        int leagueId, int season, int page = 1, CancellationToken ct = default)
    {
        // The free plan rejects the `page` parameter on the first request.
        // Only include it for subsequent pages to support paginated plans.
        var url = page <= 1
            ? $"fixtures?league={leagueId}&season={season}"
            : $"fixtures?league={leagueId}&season={season}&page={page}";
        return await GetAsync<FixtureDto>(url, ct);
    }

    private async Task<ApiFootballEnvelope<T>> GetAsync<T>(
        string relativeUrl, CancellationToken ct)
    {
        using var response = await _http.GetAsync(relativeUrl, ct);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            throw new ApiFootballAuthException("API key inválida o no autorizada (401).");

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
            throw new ApiFootballQuotaException("Límite de solicitudes alcanzado (429).");

        if (!response.IsSuccessStatusCode)
            throw new ApiFootballException(
                $"Error inesperado del proveedor: {(int)response.StatusCode} {response.ReasonPhrase}");

        var json = await response.Content.ReadAsStringAsync(ct);
        var envelope = JsonSerializer.Deserialize<ApiFootballEnvelope<T>>(json, JsonOptions)
            ?? throw new ApiFootballException("La respuesta del proveedor no pudo deserializarse.");

        // Errors field can be {} (empty object) or {"league": "..."} with real errors.
        if (envelope.Errors.HasValue
            && envelope.Errors.Value.ValueKind == System.Text.Json.JsonValueKind.Object
            && envelope.Errors.Value.EnumerateObject().Any())
        {
            var errorText = envelope.Errors.Value.ToString();
            _logger.LogWarning("API-Football devolvió errores en la respuesta: {Errors}", errorText);
            throw new ApiFootballException($"El proveedor devolvió errores: {errorText}");
        }

        return envelope;
    }
}

public class ApiFootballException : Exception
{
    public ApiFootballException(string message) : base(message) { }
}

public sealed class ApiFootballAuthException : ApiFootballException
{
    public ApiFootballAuthException(string message) : base(message) { }
}

public sealed class ApiFootballQuotaException : ApiFootballException
{
    public ApiFootballQuotaException(string message) : base(message) { }
}
