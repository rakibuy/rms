using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Uyteck.Application.DTOs.Notification;
using Uyteck.Application.Services.Interfaces;
using Uyteck.Core.Entities;
using Uyteck.Core.Interfaces;

namespace Uyteck.Application.Services.Implementations;

/// <summary>Daily Hangfire recurring job (registered in Program.cs, mirrors other RecurringJob.AddOrUpdate calls).
/// Grants Loyalty:BirthdayBonusPoints to every active customer whose Birthday month+day matches today, and
/// sends a best-effort notification via the existing SignalR/email/SMS pipeline (reused, not duplicated).</summary>
public class BirthdayRewardJob : IBirthdayRewardJob
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDbContextAccessor _dbContextAccessor;
    private readonly INotificationPusher _notificationPusher;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly ILogger<BirthdayRewardJob> _logger;

    public BirthdayRewardJob(
        IUnitOfWork unitOfWork,
        IDbContextAccessor dbContextAccessor,
        INotificationPusher notificationPusher,
        IEmailService emailService,
        ISmsService smsService,
        ILogger<BirthdayRewardJob> logger)
    {
        _unitOfWork = unitOfWork;
        _dbContextAccessor = dbContextAccessor;
        _notificationPusher = notificationPusher;
        _emailService = emailService;
        _smsService = smsService;
        _logger = logger;
    }

    public async Task RunAsync()
    {
        var db = _dbContextAccessor.GetDbContext();
        var today = DateTime.UtcNow;

        var bonusSetting = await db.Set<AppSetting>()
            .Where(s => s.Category == "Loyalty" && s.SettingKey == "Loyalty:BirthdayBonusPoints" && s.IsDeleted == false)
            .Select(s => s.SettingValue)
            .FirstOrDefaultAsync();

        var bonusPoints = int.TryParse(bonusSetting, out var b) ? b : 100;
        if (bonusPoints <= 0)
        {
            _logger.LogInformation("Birthday reward job skipped — Loyalty:BirthdayBonusPoints is 0");
            return;
        }

        // EF Core can't translate Month/Day comparisons portably across providers in all cases,
        // so pull active customers with a birthday set and filter month/day in memory (bounded, low volume table).
        var candidates = await db.Set<Customer>()
            .Where(c => c.IsDeleted == false && c.IsActive && c.Birthday != null)
            .ToListAsync();

        var birthdayCustomers = candidates
            .Where(c => c.Birthday!.Value.Month == today.Month && c.Birthday!.Value.Day == today.Day)
            .ToList();

        if (birthdayCustomers.Count == 0)
        {
            _logger.LogInformation("Birthday reward job: no customers have a birthday today.");
            return;
        }

        foreach (var customer in birthdayCustomers)
        {
            customer.LoyaltyPoints += bonusPoints;
            customer.UpdatedAt      = DateTime.UtcNow;
            await _unitOfWork.Customers.UpdateAsync(customer);

            await SendBirthdayNotificationAsync(customer, bonusPoints);
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Birthday reward job: granted {Bonus} points to {Count} customer(s).", bonusPoints, birthdayCustomers.Count);
    }

    private async Task SendBirthdayNotificationAsync(Customer customer, int bonusPoints)
    {
        try
        {
            await _notificationPusher.PushToAllAsync(new NotificationDto
            {
                Title            = "BirthdayReward",
                Message          = $"Happy Birthday {customer.Name}! {bonusPoints} bonus loyalty points have been added to your account.",
                NotificationType = "INFO",
                ActionUrl        = "/customers",
                Icon             = "pi-gift",
                IsRead           = false,
                CreatedAt        = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to push birthday notification for customer {CustomerId}", customer.Id);
        }

        if (!string.IsNullOrWhiteSpace(customer.Email))
        {
            try
            {
                await _emailService.SendGenericEmailAsync(
                    customer.Email,
                    "Happy Birthday from all of us!",
                    $"<p>Happy Birthday, {customer.Name}!</p><p>We've added <b>{bonusPoints}</b> bonus loyalty points to your account. Enjoy your day!</p>");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send birthday email to customer {CustomerId}", customer.Id);
            }
        }
        else if (!string.IsNullOrWhiteSpace(customer.Phone))
        {
            try
            {
                await _smsService.SendAsync(customer.Phone, $"Happy Birthday {customer.Name}! You've earned {bonusPoints} bonus loyalty points.");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send birthday SMS to customer {CustomerId}", customer.Id);
            }
        }
    }
}
