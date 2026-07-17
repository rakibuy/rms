namespace Uyteck.Application.Services.Interfaces;

/// <summary>Daily Hangfire recurring job — for every recurring "template" Expense whose NextRecurrenceDate
/// has arrived, clones a new PENDING Expense instance for today and advances the template's own
/// NextRecurrenceDate by its RecurrenceFrequency. Mirrors IBirthdayRewardJob's shape/registration pattern.</summary>
public interface IRecurringExpenseJob
{
    Task RunAsync();
}
