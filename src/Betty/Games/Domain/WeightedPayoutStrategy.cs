using Betty.Games.Configuration;

namespace Betty.Games.Domain;

/// <summary>Picks an outcome by weight, then a multiplier within its range.</summary>
public sealed class WeightedPayoutStrategy : IPayoutStrategy
{
    private readonly IRandomProvider _random;
    private readonly (int UpperBound, PayoutRule Rule)[] _cumulative;
    private readonly int _totalWeight;

    public WeightedPayoutStrategy(GameOptions options, IRandomProvider random)
    {
        _random = random;

        var cumulative = 0;
        _cumulative = options.PayoutRules
            .Select(rule => (cumulative += rule.Weight, rule))
            .ToArray();
        _totalWeight = cumulative;
    }

    public PayoutDraw Draw()
    {
        var rule = SelectRule();
        return new PayoutDraw(rule.Name, DrawMultiplier(rule));
    }

    private PayoutRule SelectRule()
    {
        var roll = _random.Next(0, _totalWeight);

        foreach (var (upperBound, rule) in _cumulative)
        {
            if (roll < upperBound)
                return rule;
        }

        throw new InvalidOperationException("Payout rules do not cover the roll range.");
    }

    // Uniform in steps of 0.01 within [Min, Max].
    private decimal DrawMultiplier(PayoutRule rule)
    {
        if (rule.MinMultiplier == rule.MaxMultiplier)
            return rule.MinMultiplier;

        var min = (int)(rule.MinMultiplier * PayoutRule.MultiplierScale);
        var max = (int)(rule.MaxMultiplier * PayoutRule.MultiplierScale);

        return _random.Next(min, max + 1) / (decimal)PayoutRule.MultiplierScale;
    }
}
