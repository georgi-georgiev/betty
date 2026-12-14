using Betty.Cli.Presentation;
using Betty.Cli.Presentation.Commands;
using Betty.Games.Application;
using Betty.Games.Domain;
using Betty.Wallets.Application;
using Betty.Wallets.Configuration;
using Betty.Wallets.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Betty.Tests.Cli;

public sealed class ConsoleApplicationTests
{
    private static async Task<string> RunAsync(string input, decimal payout = 0m, string gameId = "ClassicSlot")
    {
        // Real Games and Wallets modules, wired the same way as Program.cs, with a scripted game.
        var currencies = Defaults.Currencies();
        var games = new GamesApi(new GameRegistry([new StubGame(payout, gameId: gameId)]));
        var service = new WalletService(
            new InMemoryWalletRepository(), games, Options.Create(new WalletOptions()), Options.Create(currencies),
            new FakeTimeProvider(), NullLogger<WalletService>.Instance);

        var output = new StringWriter();
        var ui = new TextStreamUserInterface(new StringReader(input), output);
        var view = new WalletView(ui, service, new MoneyFormatter(currencies));

        IConsoleCommand[] commands =
        [
            new DepositConsoleCommand(service, view),
            new WithdrawConsoleCommand(service, view),
            new BetConsoleCommand(service, view),
            new GameConsoleCommand(games, view),
            new ExitConsoleCommand(view)
        ];

        await new ConsoleApplication(service, games, ui, view, commands).RunAsync();

        return output.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public async Task StartsWithZeroBalance_AndSaysGoodbye()
    {
        var output = await RunAsync("exit\n");

        Assert.StartsWith("Welcome to Betty!\nBalance: $0.00\n", output);
        Assert.Contains("Goodbye! Final balance: $0.00", output);
        Assert.Contains("Good luck and hope to speak to you soon!", output);
    }

    [Fact]
    public async Task EveryOperation_DisplaysTheNewBalance()
    {
        var output = await RunAsync("deposit 100\nwithdraw 30.50\nbet 5\nexit\n", payout: 15m);

        Assert.Contains("Balance: $100.00", output);
        Assert.Contains("Balance: $69.50", output);
        Assert.Contains("Payout $15.00", output);
        Assert.Contains("Balance: $79.50", output);
        Assert.Contains("Final balance: $79.50", output);
    }

    [Fact]
    public async Task LosingBet_IsReported()
    {
        var output = await RunAsync("deposit 20\nbet 5\nexit\n", payout: 0m);

        Assert.Contains("You lost $5.00.", output);
        Assert.Contains("Balance: $15.00", output);
    }

    [Theory]
    [InlineData("deposit -5", "Amount must be positive")]
    [InlineData("deposit 0", "Amount must be positive")]
    [InlineData("deposit 1.234", "Amount must be positive")]
    [InlineData("deposit abc", "Usage: deposit <amount>")]
    [InlineData("deposit", "Usage: deposit <amount>")]
    [InlineData("withdraw 1 2", "Usage: withdraw <amount>")]
    [InlineData("withdraw 10", "Insufficient funds.")]
    [InlineData("bet 5", "Insufficient funds.")]
    [InlineData("jump", "Unknown command.")]
    public async Task InvalidInput_IsReportedAndBalanceUnchanged(string line, string expected)
    {
        var output = await RunAsync(line + "\nexit\n");

        Assert.Contains(expected, output);
        Assert.Contains("Final balance: $0.00", output);
    }

    [Fact]
    public async Task ConfiguredGameId_IsUsedForBets()
    {
        var output = await RunAsync("deposit 10\nbet 5\nexit\n", payout: 15m, gameId: "RenamedSlot");

        Assert.Contains("Final balance: $20.00", output);
    }

    [Fact]
    public async Task Withdrawal_RejectsExcessPrecisionEvenIfParsingRoundsItAway()
    {
        var output = await RunAsync("deposit 1.000\nwithdraw 0.999999999999999999999999999999999\nexit\n");

        Assert.Contains("Amount must be positive", output);
        Assert.Contains("Final balance: $1.00", output);
    }

    [Fact]
    public async Task BetOutsideLimits_IsRejected()
    {
        var output = await RunAsync("deposit 100\nbet 11\nbet 0.5\nexit\n");

        Assert.Equal(2, output.Split("outside the allowed limits").Length - 1);
        Assert.Contains("Final balance: $100.00", output);
    }

    [Fact]
    public async Task CommandsAreCaseInsensitive_AndBlankLinesIgnored()
    {
        var output = await RunAsync("\n   \nDEPOSIT 10\nWITHDRAW 1\nEXIT\n");

        Assert.Contains("Final balance: $9.00", output);
    }

    [Fact]
    public async Task EndOfInput_ExitsGracefully()
    {
        var output = await RunAsync("deposit 10\n");

        Assert.Contains("Goodbye! Final balance: $10.00", output);
    }

    [Theory]
    [InlineData("balance")]
    [InlineData("history")]
    public async Task RemovedCommands_AreRejected(string command)
    {
        var output = await RunAsync($"deposit 10\n{command}\nexit\n");

        Assert.Contains("Commands: deposit <amount>, withdraw <amount>, bet <amount>, game <id>, exit\n", output);
        Assert.Contains("Unknown command.", output);
        Assert.Contains("Final balance: $10.00", output);
    }

    [Fact]
    public async Task GameCommand_SelectsAnExistingGame_AndRejectsUnknownOnes()
    {
        var output = await RunAsync("game classicslot\ngame nope\ngame\nexit\n");

        Assert.Contains("Game set to ClassicSlot.", output);
        Assert.Contains("Unknown game.", output);
        Assert.Contains("Usage: game <id>", output);
    }

    [Fact]
    public async Task ExitWithArguments_IsRejected()
    {
        var output = await RunAsync("exit now\nexit\n");

        Assert.Contains("Usage: exit", output);
    }
}
