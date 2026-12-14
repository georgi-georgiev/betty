namespace Betty.Games.Configuration;

/// <summary>Rules of one game, loaded once at startup.</summary>
public sealed class GameOptions
{
    public string GameId { get; init; } = "ClassicSlot";

    public int Version { get; init; }

    public Dictionary<string, BetLimits> BetLimits { get; init; } =
        new(StringComparer.OrdinalIgnoreCase);

    public List<PayoutRule> PayoutRules { get; init; } = new();
}

public sealed class BetLimits
{
    public decimal Min { get; init; }
    public decimal Max { get; init; }
}

/// <summary>One outcome: chosen by <c>Weight</c>, then a multiplier is drawn between Min and Max.</summary>
public sealed class PayoutRule
{
    internal const int MultiplierScale = 100;

    public string Name { get; init; } = string.Empty;
    public int Weight { get; init; }
    public decimal MinMultiplier { get; init; }
    public decimal MaxMultiplier { get; init; }
}
