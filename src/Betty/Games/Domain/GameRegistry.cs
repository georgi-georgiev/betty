using System.Diagnostics.CodeAnalysis;

namespace Betty.Games.Domain;

public sealed class GameRegistry : IGameRegistry
{
    private readonly Dictionary<string, IGame> _games;

    public GameRegistry(IEnumerable<IGame> games)
    {
        _games = games.ToDictionary(g => g.Id, StringComparer.OrdinalIgnoreCase);
        DefaultId = _games.Values.FirstOrDefault()?.Id
            ?? throw new InvalidOperationException("At least one game must be registered.");
    }

    public string DefaultId { get; }

    public bool TryGet(string id, [NotNullWhen(true)] out IGame? game) => _games.TryGetValue(id, out game);
}
