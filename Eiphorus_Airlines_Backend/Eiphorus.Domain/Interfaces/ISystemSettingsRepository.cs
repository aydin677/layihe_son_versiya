using Eiphorus.Domain.Entities;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Repository for system-wide settings.
/// Only one SystemSettings record should exist in the database.
/// </summary>
public interface ISystemSettingsRepository : IRepository<SystemSettings>
{
    /// <summary>
    /// Gets the system settings. Creates default settings if none exist.
    /// </summary>
    Task<SystemSettings> GetSettingsAsync(CancellationToken cancellationToken = default);
}
