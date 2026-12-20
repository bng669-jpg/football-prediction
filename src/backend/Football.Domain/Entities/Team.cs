namespace Football.Domain.Entities;

public class Team
{
    private Team() { }

    public Guid Id { get; private set; }
    public int ExternalId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Country { get; private set; }

    public static Team Create(int externalId, string name, string? country = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new Team
        {
            Id = Guid.NewGuid(),
            ExternalId = externalId,
            Name = name,
            Country = country
        };
    }

    public void UpdateName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }
}
