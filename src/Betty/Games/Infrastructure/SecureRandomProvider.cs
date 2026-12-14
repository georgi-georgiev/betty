using System.Security.Cryptography;
using Betty.Games.Domain;

namespace Betty.Games.Infrastructure;

/// <summary>Cryptographically secure random numbers.</summary>
public sealed class SecureRandomProvider : IRandomProvider
{
    public int Next(int minInclusive, int maxExclusive) =>
        RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
}
