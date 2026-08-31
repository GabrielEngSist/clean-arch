namespace Dev.Time.Tracker.Domain.Progression;

public enum AttributeKind
{
    Charisma,
    Strength,
    Agility,
    Intelligence,
    Stamina
}

public sealed record HeroAttributes(
    int Charisma = 0,
    int Strength = 0,
    int Agility = 0,
    int Intelligence = 0,
    int Stamina = 0)
{
    public static HeroAttributes Zero { get; } = new();

    public int Get(AttributeKind kind) => kind switch
    {
        AttributeKind.Charisma => Charisma,
        AttributeKind.Strength => Strength,
        AttributeKind.Agility => Agility,
        AttributeKind.Intelligence => Intelligence,
        AttributeKind.Stamina => Stamina,
        _ => 0
    };

    public HeroAttributes Add(HeroAttributes delta) => new(
        Charisma + delta.Charisma,
        Strength + delta.Strength,
        Agility + delta.Agility,
        Intelligence + delta.Intelligence,
        Stamina + delta.Stamina);

    public HeroAttributes AddHint(AttributeKind kind, int amount)
    {
        amount = Math.Max(0, amount);
        return kind switch
        {
            AttributeKind.Charisma => this with { Charisma = Charisma + amount },
            AttributeKind.Strength => this with { Strength = Strength + amount },
            AttributeKind.Agility => this with { Agility = Agility + amount },
            AttributeKind.Intelligence => this with { Intelligence = Intelligence + amount },
            AttributeKind.Stamina => this with { Stamina = Stamina + amount },
            _ => this
        };
    }
}
