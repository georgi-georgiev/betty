namespace Betty.Games.Domain;

/// <summary>Source of randomness, injectable for tests.</summary>
public interface IRandomProvider
{
    /// <summary>Returns an integer in [minInclusive, maxExclusive).</summary>
    int Next(int minInclusive, int maxExclusive);
}
