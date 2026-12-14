using Betty.Games.Application;
using Betty.Games.Configuration;
using Betty.Games.Contracts;
using Betty.Games.Domain;
using Betty.Games.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Betty.Games;

public static class GamesModule
{
    public const string ClassicSlotSection = "Games:ClassicSlot";

    /// <summary>Registers the Games context and exposes it through <see cref="IGamesApi"/>.</summary>
    public static IServiceCollection AddGamesModule(this IServiceCollection services)
    {
        services.AddOptions<GameOptions>().BindConfiguration(ClassicSlotSection).ValidateOnStart();
        services.AddSingleton<IValidateOptions<GameOptions>, GameOptionsValidator>();
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<GameOptions>>().Value);

        services.AddSingleton<IRandomProvider, SecureRandomProvider>();
        services.AddSingleton<IPayoutStrategy, WeightedPayoutStrategy>();
        services.AddSingleton<IGame, SlotGame>();
        services.AddSingleton<IGameRegistry, GameRegistry>();

        services.AddSingleton<IGamesApi, GamesApi>();

        return services;
    }
}
