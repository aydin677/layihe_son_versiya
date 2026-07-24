namespace Eiphorus.Application.DTOs.Extras;

/// <summary>
/// Ek hizmet seçeneği yanıt DTO'su.
/// Frontend extras.js'deki baggageOptions, mealOptions, assistanceOptions yapısıyla uyumludur.
/// </summary>
public class ExtraOptionResponse
{
    public int    Id          { get; set; }

    /// <summary>"Baggage", "Meal" veya "Assistance"</summary>
    public string Category    { get; set; } = string.Empty;

    public string Title       { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price      { get; set; }
}
