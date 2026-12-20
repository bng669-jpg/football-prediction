using System.Text.Json;
using System.Text.Json.Serialization;

namespace Football.Infrastructure.ApiFootball.Dtos;

public sealed class ApiFootballEnvelope<T>
{
    [JsonPropertyName("errors")]
    public JsonElement? Errors { get; init; }

    [JsonPropertyName("results")]
    public int Results { get; init; }

    [JsonPropertyName("paging")]
    public PagingDto Paging { get; init; } = new();

    [JsonPropertyName("response")]
    public List<T> Response { get; init; } = [];
}

public sealed class PagingDto
{
    [JsonPropertyName("current")]
    public int Current { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }
}
