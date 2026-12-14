# Betty Wallet

A .NET 8 console application that simulates a player's casino wallet. Each session starts with a $0.00 balance. The console displays the balance after each operation and shows the final balance when the player exits.

## Run the application

With the .NET 8 SDK installed, run the following command from the solution directory.

```bash
dotnet run --project src/Betty
```

| Command | Result |
| --- | --- |
| `deposit <amount>` | Adds funds to the wallet. |
| `withdraw <amount>` | Removes funds if the wallet has sufficient balance. |
| `bet <amount>` | Plays one round and displays the payout and updated balance. |
| `game <id>` | Chooses the game that later bets are played on. Only `ClassicSlot` is registered. |
| `exit` | Prints the final balance and ends the session. |

Enter amounts as positive numbers, using a decimal point for cents. For example, enter `deposit 20.00`, `withdraw 5.00`, or `bet 2.00`. Rejected operations leave the balance unchanged.

## Game rules

The game accepts stakes from $1.00 through $10.00, inclusive.

| Probability | Payout |
| --- | --- |
| 50% | No payout |
| 40% | 0.01× to 2.00× the stake |
| 10% | 2.00× to 10.00× the stake |

Within each payout band, the game draws the multiplier uniformly in steps of 0.01×. It rounds the payout to the currency's precision, with midpoint values rounded away from zero.

`New balance = previous balance − stake + payout`

The payout is the amount returned after deducting the stake. For example, a $10.00 bet at 0.55× pays $5.50 and reduces the balance by $4.50.

## Architecture

The code is organised into bounded contexts (DDD) inside one project. Each context is a folder, and each folder is a namespace. When a context is ready to leave, its folder becomes its own project, and later its own service.

```
src/Betty/
  SharedKernel/        Money and the currency catalog; shared by every context
  Games/
    Contracts/         IGamesApi and its DTOs: the only public surface of Games
    Domain/ Application/ Configuration/ Infrastructure/
    GamesModule.cs     AddGamesModule(): registers the context
  Wallets/
    Contracts/         IWalletService, commands and results: the only public surface of Wallets
    Domain/ Application/ Configuration/ Infrastructure/
    WalletsModule.cs   AddWalletsModule()
  Cli/Presentation/    Console front end
  Program.cs           Composition root
tests/Betty.Tests/
  SharedKernel/ Games/ Wallets/ Cli/   Tests mirror the contexts, so they move with them
  Architecture/                        Enforces the boundaries below
```

Dependencies point one way only:

```
Cli ──► Wallets.Contracts ──► SharedKernel
 └────► Games.Contracts   ──► SharedKernel
Wallets (internals) ──► Games.Contracts
```

[`BoundedContextTests`](tests/Betty.Tests/Architecture/BoundedContextTests.cs) uses NetArchTest to fail the build when a boundary is crossed:

- Code outside a context may use only that context's `Contracts` namespace. Wallets calls Games through `IGamesApi`, never `IGame` or `GameRegistry`. Only `Program.cs`, the composition root, may reference module internals.
- `Contracts` depend only on the shared kernel, so each can later ship as its own package.
- The shared kernel depends on no context, and no context depends on the CLI.
- Inside a context, `Domain` does not depend on `Application` or `Infrastructure`, and `Application` does not depend on `Infrastructure`.
- Every type sits in a known context folder, so new code cannot slip past the rules.

Other design points:

- **Remote-ready contracts.** `IGamesApi` is async and exchanges only DTOs, so an HTTP or gRPC client can implement it. `PlayRoundRequest` carries the wallet request ID as a round ID so a remote Games service can deduplicate retries.
- **Anti-corruption layer.** `GamesTranslator` in Wallets maps Games types (`BetRejection`, `GameRoundResult`) to Wallets types (`WalletError`, `GameRound`). A change to the Games contract stops there.
- **Module registration.** Each context registers itself with one call (`AddSharedKernel`, `AddGamesModule`, `AddWalletsModule`) and binds only its own configuration section.
- **Shared kernel.** Both contexts need the same currencies, so `Money` and the `Currencies` settings section live in the shared kernel. Keep it small, because everything in it couples every service.

### Extracting a context

1. **To its own project.** Move `src/Betty/Games/Contracts` into a `Betty.Games.Contracts` project and the rest of `src/Betty/Games` into `Betty.Games`. Namespaces stay the same, so no code changes. Move `tests/Betty.Tests/Games` with it.
2. **To its own service.** Host `Betty.Games` behind an HTTP or gRPC endpoint that implements `IGamesApi`, with its own `Currencies` and `Games` settings. In the remaining app, replace `AddGamesModule()` with a registration of an `IGamesApi` client. Wallets does not change, and its tests already run against a stub of `IGamesApi`.

Wallets can move out the same way, with the CLI calling `IWalletService` through a client.

## Implementation

- `Money` uses decimal arithmetic and enforces currency and precision compatibility.
- The wallet service validates deposits, withdrawals, and bets. The Games context calculates outcomes through an injectable random provider.
- The repository commits the balance, transaction record, and request result together. It serializes mutations to the same wallet and returns the original result when an identical request is replayed with the same request ID.
- The wallet and transaction records are held in memory for the session.

[Application settings](src/Betty/appsettings.json) define the currencies (`Currencies`), the default currency and deposit ceiling (`Wallet`), and the bet limits and payout rules (`Games`). The app validates configuration at startup. The default currency is USD. The deposit ceiling applies to the resulting balance after a deposit. Game winnings can take the balance above that ceiling.

### Patterns

- **Command pattern.** Each console command implements `IConsoleCommand`, and `ConsoleApplication` looks it up by name. This removes the `if`/`switch` on command names, so adding a command means one new class and one DI registration. `AmountCommand` holds the parsing shared by deposit, withdraw, and bet.
- **Input/output abstraction.** `IUserInterface` hides where lines are read from and written to. The wallet logic and commands never touch `Console`, so tests feed in text and read the output, and another front end can replace the console. `WalletView` keeps all player-facing text in one place.
- **Strategy.** `IPayoutStrategy` decides the outcome and multiplier. `WeightedPayoutStrategy` implements the weighted rules from configuration. `SlotGame` only validates bets and applies the draw, so the payout maths can change without touching bet validation.
- **Registry.** Inside Games, `IGameRegistry` finds a game by ID. `GamesApi` exposes it, so the wallet service and the `game` command agree on which games exist.
- **Dependency injection.** Dependencies are passed through constructors. Each module registers its own services, and `Program.cs` composes the modules. Tests swap in fakes for randomness, time, games, and input/output.

## Design decisions

The task only needs one currency, one game and a wallet in memory. I went further than that on purpose, because I wanted the design to be easy to extend.

- **Multiple games.** Games sit behind `IGame` and are found by ID, so a new game doesn't need changes in the Wallets context.
- **Multiple currencies.** Currencies and their decimal places come from the config. `Money` refuses to mix currencies, and I didn't add any conversion.
- **Transaction history.** Every deposit, withdrawal and bet is saved with the balance before and after, so the balance can be checked against the history.
- **Replaceable storage.** The service only knows `IWalletRepository` (an application port), so the in-memory store can be swapped for a database later.
- **Safe concurrent access.** Changes to the same wallet run one at a time, and each change is applied completely or not at all.
- **Idempotent requests.** Every change has a request ID. If the same request comes in again, it returns the first result. If the ID is reused for a different request, it is rejected.

## Extension points

- **Add a game.** In `src/Betty/Games`, implement `IGame` and register it in `GamesModule` with a unique ID. The game validates the stake and calculates the payout, while the wallet service handles settlement. The player picks it with `game <id>`. To change how a game pays out without a new game, implement `IPayoutStrategy`.
- **Add a console command.** Implement `IConsoleCommand` and register it.
- **Add another front end.** Implement `IUserInterface`, or call `IWalletService` directly.
- **Persist wallets across sessions.** Implement `IWalletRepository` with a database and reuse wallet IDs across sessions. Each mutation should check the request ID under concurrency control and commit the balance, transaction, and request result in one database transaction.
- **Add an HTTP API.** Add a front end next to `Cli` that calls `IWalletService` from authenticated endpoints that authorize access to the requested wallet. Accept a client-supplied request ID for each mutation so a retry can return the original result.

## Run the tests

```bash
dotnet test -c Release
```

Tests are grouped by context. They cover the bounded-context rules, console commands, module wiring with the shipped settings, the Games contract, the game registry, the payout strategy, amount validation, payout boundaries and probabilities, balance reconciliation, concurrent wallet operations, duplicate requests, and rollback before commit.
