using System.Diagnostics.CodeAnalysis;

namespace Betty.Games.Domain;

/// <summary>Finds games by ID.</summary>
public interface IGameRegistry
{
    /// <summary>The game used until another is chosen.</summary>
    string DefaultId { get; }

    bool TryGet(string id, [NotNullWhen(true)] out IGame? game);
}
