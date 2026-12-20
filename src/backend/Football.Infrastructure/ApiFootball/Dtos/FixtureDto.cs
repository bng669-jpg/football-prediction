using System.Text.Json;
using System.Text.Json.Serialization;

namespace Football.Infrastructure.ApiFootball.Dtos;

public sealed class FixtureDto
{
    [JsonPropertyName("fixture")]
    public FixtureInfoDto Fixture { get; init; } = new();

    [JsonPropertyName("league")]
    public FixtureLeagueDto League { get; init; } = new();

    [JsonPropertyName("teams")]
    public FixtureTeamsDto Teams { get; init; } = new();

    [JsonPropertyName("goals")]
    public FixtureGoalsDto Goals { get; init; } = new();
}

public sealed class FixtureInfoDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("date")]
    public DateTimeOffset? Date { get; init; }

    [JsonPropertyName("status")]
    public FixtureStatusDto Status { get; init; } = new();
}

public sealed class FixtureStatusDto
{
    [JsonPropertyName("short")]
    public string Short { get; init; } = string.Empty;
}

public sealed class FixtureLeagueDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("country")]
    public string Country { get; init; } = string.Empty;

    [JsonPropertyName("season")]
    public int Season { get; init; }

    [JsonPropertyName("round")]
    public string Round { get; init; } = string.Empty;
}

public sealed class FixtureTeamsDto
{
    [JsonPropertyName("home")]
    public FixtureTeamDto Home { get; init; } = new();

    [JsonPropertyName("away")]
    public FixtureTeamDto Away { get; init; } = new();
}

public sealed class FixtureTeamDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;
}

public sealed class FixtureGoalsDto
{
    [JsonPropertyName("home")]
    public int? Home { get; init; }

    [JsonPropertyName("away")]
    public int? Away { get; init; }
}
