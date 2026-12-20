using System.ComponentModel.DataAnnotations;

namespace Football.Infrastructure.ApiFootball.Options;

public sealed class ApiFootballOptions
{
    public const string SectionName = "ApiFootball";

    [Required]
    public string BaseUrl { get; init; } = string.Empty;

    [Required]
    public string ApiKey { get; init; } = string.Empty;

    public List<LeagueConfiguration> Leagues { get; init; } = [];
}

public sealed class LeagueConfiguration
{
    [Range(1, int.MaxValue)]
    public int LeagueId { get; init; }

    [Required]
    public string Name { get; init; } = string.Empty;

    [Required]
    public string Country { get; init; } = string.Empty;

    [Range(2000, 2100)]
    public int Season { get; init; }

    public bool Enabled { get; init; } = true;
}
