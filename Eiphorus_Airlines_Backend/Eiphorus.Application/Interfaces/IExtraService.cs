using Eiphorus.Application.DTOs.Extras;

namespace Eiphorus.Application.Interfaces;

/// <summary>
/// Bagaj, yemek ve yardım seçenekleri servis contract'ı.
/// </summary>
public interface IExtraService
{
    Task<IEnumerable<ExtraOptionResponse>> GetAllExtrasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Kategoriye göre filtreler. Örn: "Baggage", "Meal", "Assistance"
    /// </summary>
    Task<IEnumerable<ExtraOptionResponse>> GetExtrasByCategoryAsync(
        string category,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Update extra option price (Admin).
    /// </summary>
    Task<ExtraOptionResponse?> UpdateExtraPriceAsync(
        int id,
        decimal price,
        CancellationToken cancellationToken = default);
}
