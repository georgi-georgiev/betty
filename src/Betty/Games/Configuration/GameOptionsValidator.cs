using Betty.SharedKernel.Currencies;
using Microsoft.Extensions.Options;

namespace Betty.Games.Configuration;

/// <summary>Validates game rules at startup.</summary>
public sealed class GameOptionsValidator(IOptions<CurrencyCatalog> currencyCatalog) : IValidateOptions<GameOptions>
{
    private const int RequiredTotalWeight = 100;
    private const int MultiplierPrecision = 2;

    public ValidateOptionsResult Validate(string? name, GameOptions options)
    {
        var errors = new List<string>();
        var currencies = currencyCatalog.Value;

        if (string.IsNullOrWhiteSpace(options.GameId))
            errors.Add("GameId is required.");

        if (options.Version <= 0)
            errors.Add("Version must be positive.");

        if (options.BetLimits.Count == 0)
            errors.Add("BetLimits must define at least one currency.");

        foreach (var (code, limits) in options.BetLimits)
        {
            if (!currencies.TryGetValue(code, out var currency))
            {
                errors.Add($"BetLimits: currency '{code}' is not configured in Currencies.");
                continue;
            }

            if (limits.Min <= 0)
                errors.Add($"BetLimits[{code}]: Min must be positive.");

            if (limits.Max < limits.Min)
                errors.Add($"BetLimits[{code}]: Max must be >= Min.");

            if (decimal.Round(limits.Min, currency.DecimalPlaces) != limits.Min ||
                decimal.Round(limits.Max, currency.DecimalPlaces) != limits.Max)
                errors.Add($"BetLimits[{code}]: amounts exceed {currency.DecimalPlaces} decimal places.");
        }

        if (options.PayoutRules.Count == 0)
            errors.Add("PayoutRules must not be empty.");

        foreach (var rule in options.PayoutRules)
        {
            if (string.IsNullOrWhiteSpace(rule.Name))
                errors.Add("Every payout rule needs a Name.");

            if (rule.Weight <= 0)
                errors.Add($"PayoutRule '{rule.Name}': Weight must be positive.");

            if (rule.MinMultiplier < 0)
                errors.Add($"PayoutRule '{rule.Name}': MinMultiplier cannot be negative.");

            if (rule.MaxMultiplier < rule.MinMultiplier)
                errors.Add($"PayoutRule '{rule.Name}': MaxMultiplier must be >= MinMultiplier.");

            if (decimal.Round(rule.MinMultiplier, MultiplierPrecision) != rule.MinMultiplier ||
                decimal.Round(rule.MaxMultiplier, MultiplierPrecision) != rule.MaxMultiplier)
                errors.Add($"PayoutRule '{rule.Name}': multipliers support at most {MultiplierPrecision} decimal places.");

            const decimal maxDrawMultiplier = (int.MaxValue - 1) / (decimal)PayoutRule.MultiplierScale;
            if (rule.MinMultiplier < rule.MaxMultiplier && rule.MaxMultiplier > maxDrawMultiplier)
                errors.Add($"PayoutRule '{rule.Name}': ranged multipliers must be at most {maxDrawMultiplier}.");
        }

        var totalWeight = options.PayoutRules.Sum(r => (long)r.Weight);
        if (options.PayoutRules.Count > 0 && totalWeight != RequiredTotalWeight)
            errors.Add($"PayoutRule weights must sum to {RequiredTotalWeight} (got {totalWeight}).");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
