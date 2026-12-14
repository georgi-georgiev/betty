using Betty.Cli.Hosting;
using Betty.Cli.Presentation;
using Betty.Cli.Presentation.Commands;
using Betty.Games;
using Betty.SharedKernel;
using Betty.Wallets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Load appsettings.json from the binary's folder.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

var services = builder.Services;

// Bounded contexts. To run Games as a separate service, replace AddGamesModule() with a
// registration of an IGamesApi client; the Wallets module does not change.
services.AddSharedKernel();
services.AddGamesModule();
services.AddWalletsModule();

// Console front end.
services.AddSingleton<MoneyFormatter>();
services.AddSingleton<IUserInterface>(_ => new TextStreamUserInterface(Console.In, Console.Out));
services.AddSingleton<WalletView>();

services.AddSingleton<IConsoleCommand, DepositConsoleCommand>();
services.AddSingleton<IConsoleCommand, WithdrawConsoleCommand>();
services.AddSingleton<IConsoleCommand, BetConsoleCommand>();
services.AddSingleton<IConsoleCommand, GameConsoleCommand>();
services.AddSingleton<IConsoleCommand, ExitConsoleCommand>();
services.AddSingleton<ConsoleApplication>();

using var host = builder.Build();

try
{
    await host.StartAsync(); // fails here on invalid configuration
}
catch (Exception ex) when (StartupValidation.Failures(ex) is { Count: > 0 } failures)
{
    Console.Error.WriteLine("Invalid configuration:");
    foreach (var failure in failures)
        Console.Error.WriteLine($"  - {failure}");
    return 1;
}

var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

await host.Services.GetRequiredService<ConsoleApplication>().RunAsync(lifetime.ApplicationStopping);

await host.StopAsync();
return 0;

