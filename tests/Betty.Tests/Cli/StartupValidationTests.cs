using Betty.Cli.Hosting;
using Betty.Games;
using Betty.SharedKernel;
using Betty.Wallets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Betty.Tests.Cli;

/// <summary>Start-up exceptions become a readable list of settings failures.</summary>
public sealed class StartupValidationTests
{
    private static OptionsValidationException Invalid(params string[] failures) =>
        new(Options.DefaultName, typeof(object), failures);

    [Fact]
    public void SingleValidationException_ReturnsItsFailures()
    {
        var failures = StartupValidation.Failures(Invalid("a", "b"));

        Assert.Equal(["a", "b"], failures);
    }

    [Fact]
    public void AggregateOfValidationExceptions_ReturnsEachFailureOnce()
    {
        var ex = new AggregateException(Invalid("shared"), Invalid("shared", "wallet"), Invalid("shared"));

        Assert.Equal(["shared", "wallet"], StartupValidation.Failures(ex));
    }

    [Fact]
    public void NestedAggregate_IsFlattened()
    {
        var ex = new AggregateException(new AggregateException(Invalid("inner")), Invalid("outer"));

        // Flatten() lists direct children before nested ones, so compare without order.
        Assert.Equal(["inner", "outer"], StartupValidation.Failures(ex).Order());
    }

    [Fact]
    public void OtherException_IsNotReported()
    {
        Assert.Empty(StartupValidation.Failures(new InvalidOperationException("boom")));
    }

    [Fact]
    public void AggregateWithANonValidationException_IsNotReported()
    {
        // Reporting only the settings part would hide the real error.
        var ex = new AggregateException(Invalid("a"), new InvalidOperationException("boom"));

        Assert.Empty(StartupValidation.Failures(ex));
    }

    [Fact]
    public void EmptyAggregate_IsNotReported()
    {
        Assert.Empty(StartupValidation.Failures(new AggregateException()));
    }

    [Fact]
    public async Task BadCurrency_FailsSeveralValidators_AndIsReportedOnce()
    {
        // The regression: the currency catalog is read by its own validator and by the
        // Games and Wallets validators, so the host throws an AggregateException.
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Currencies:USD:DecimalPlaces"] = "12"
        });
        builder.Logging.ClearProviders();
        builder.Services.AddSharedKernel();
        builder.Services.AddGamesModule();
        builder.Services.AddWalletsModule();
        using var host = builder.Build();

        var ex = await Assert.ThrowsAnyAsync<Exception>(() => host.StartAsync());

        Assert.IsType<AggregateException>(ex);
        Assert.Equal(["Currency 'USD': DecimalPlaces must be between 0 and 8."], StartupValidation.Failures(ex));
    }
}
