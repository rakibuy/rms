namespace Uyteck.Application.Services.Interfaces;

/// <summary>Daily Hangfire recurring job — grants a configurable bonus (Loyalty:BirthdayBonusPoints) to
/// customers whose Birthday month+day matches today, and notifies them via the existing notification pipeline.</summary>
public interface IBirthdayRewardJob
{
    Task RunAsync();
}
