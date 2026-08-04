using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for SystemSettings.
/// Ensures only one settings record exists.
/// </summary>
public class SystemSettingsRepository : Repository<SystemSettings>, ISystemSettingsRepository
{
    public SystemSettingsRepository(AppDbContext context) : base(context) { }

    /// <summary>
    /// Gets the system settings. Creates default settings if none exist.
    /// </summary>
    public async Task<SystemSettings> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _dbSet
            .OrderBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (settings == null)
        {
            // Create default settings if none exist
            settings = new SystemSettings
            {
                RefundOver7Days = 100,
                Refund24hTo7d = 80,
                Refund3hTo24h = 50,
                AllowCancellationUnder3h = false,
                AllowCancellationAfterCheckin = false,
                DefaultLanguage = "en",
                DefaultCurrency = "USD",
                DefaultTimezone = "UTC",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _dbSet.AddAsync(settings, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return settings;
    }
}
