namespace Football.Domain.Entities;

public class League
{
    private readonly List<Season> _seasons = [];

    private League() { }

    public Guid Id { get; private set; }
    public int ExternalId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public IReadOnlyCollection<Season> Seasons => _seasons.AsReadOnly();

    public static League Create(int externalId, string name, string country)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(country);
        return new League
        {
            Id = Guid.NewGuid(),
            ExternalId = externalId,
            Name = name,
            Country = country
        };
    }
}
