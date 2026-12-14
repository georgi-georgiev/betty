namespace Betty.Games.Domain;

/// <summary>An outcome name and its stake multiplier.</summary>
public sealed record PayoutDraw(string Outcome, decimal Multiplier);

/// <summary>Decides a game's payout.</summary>
public interface IPayoutStrategy
{
    PayoutDraw Draw();
}
