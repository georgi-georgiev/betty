using Betty.Cli.Presentation;
using Betty.Games;
using Betty.Games.Configuration;
using Betty.Games.Contracts;
using Betty.SharedKernel;
using Betty.SharedKernel.Currencies;
using Betty.Wallets;
using Betty.Wallets.Configuration;
using Betty.Wallets.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Betty.Tests.Cli;

/// <summary>The shipped settings and the module registrations work together.</summary>
public sealed class CompositionTests
{
    private static ServiceProvider BuildModules(IConfiguration config)
    {
        var services = new ServiceCollection();
        services.AddSingleton(config);
        services.AddLogging();
        services.AddSharedKernel();
        services.AddGamesModule();
        services.AddWalletsModule();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    private static IConfiguration ShippedSettings() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .Build();

    [Fact]
    public void ShippedAppSettings_BindAndValidate()
    {
        using var sp = BuildModules(ShippedSettings());

        // Reading .Value runs the validators.
        var currencies = sp.GetRequiredService<IOptions<CurrencyCatalog>>().Value;
        var wallet = sp.GetRequiredService<IOptions<WalletOptions>>().Value;
        var game = sp.GetRequiredService<IOptions<GameOptions>>().Value;

        Assert.Equal(2, currencies.DecimalPlacesFor("usd"));
        Assert.Equal("$", currencies["USD"].Symbol);
        Assert.Equal("USD", wallet.DefaultCurrency);
        Assert.Equal(1m, game.BetLimits["usd"].Min);
        Assert.Equal(10m, game.BetLimits["USD"].Max);
        Assert.Equal([50, 40, 10], game.PayoutRules.Select(r => r.Weight));
    }

    [Fact]
    public async Task Modules_PlayABetEndToEnd()
    {
        using var sp = BuildModules(ShippedSettings());
        var wallets = sp.GetRequiredService<IWalletService>();
        var games = sp.GetRequiredService<IGamesApi>();

        var walletId = await wallets.CreateWalletAsync();
        await wallets.DepositAsync(new DepositCommand(Guid.NewGuid(), walletId, new Money(20m, "USD")));
        var game = await games.GetDefaultGameAsync();
        var result = await wallets.BetAsync(new BetCommand(Guid.NewGuid(), walletId, new Money(5m, "USD"), game.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(15m + result.Game!.Payout.Amount, result.Balance.Amount);
    }

    [Fact]
    public void InvalidSettings_FailValidation()
    {
        var config = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Wallet:DefaultCurrency"] = "EUR" })
            .Build();
        using var sp = BuildModules(config);

        Assert.Throws<OptionsValidationException>(() => sp.GetRequiredService<IOptions<WalletOptions>>().Value);
    }
}
