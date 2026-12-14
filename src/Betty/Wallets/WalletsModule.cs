using Betty.Wallets.Application;
using Betty.Wallets.Configuration;
using Betty.Wallets.Contracts;
using Betty.Wallets.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Betty.Wallets;

public static class WalletsModule
{
    /// <summary>
    /// Registers the Wallets context and exposes it through <see cref="IWalletService"/>.
    /// Needs an <c>IGamesApi</c> from the host: the in-process Games module today, a remote client later.
    /// </summary>
    public static IServiceCollection AddWalletsModule(this IServiceCollection services)
    {
        services.AddOptions<WalletOptions>().BindConfiguration(WalletOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<WalletOptions>, WalletOptionsValidator>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IWalletRepository, InMemoryWalletRepository>();
        services.AddSingleton<IWalletService, WalletService>();

        return services;
    }
}
