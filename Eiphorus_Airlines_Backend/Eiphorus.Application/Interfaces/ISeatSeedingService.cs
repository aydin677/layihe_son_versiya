using Eiphorus.Domain.Entities;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Service for generating seats for flights based on aircraft cabin configuration.
/// </summary>
public interface ISeatSeedingService
{
    /// <summary>
    /// Generates seats for all flights that don't have seats yet.
    /// </summary>
    Task SeedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates seats for a specific flight based on its aircraft cabin configuration.
    /// Returns the number of seats generated.
    /// </summary>
    Task<int> SeedFlightSeatsAsync(Flight flight, CancellationToken cancellationToken = default);
}
