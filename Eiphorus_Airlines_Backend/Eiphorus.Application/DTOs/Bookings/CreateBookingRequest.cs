namespace Eiphorus.Application.DTOs.Bookings;

/// <summary>
/// Checkout aşamasında rezervasyon oluşturma isteği DTO'su.
/// Frontend check_out.js'deki selectedBooking (localStorage) yapısından beslenir.
/// </summary>
public class CreateBookingRequest
{
    public int    FlightId      { get; set; }

    /// <summary>"Economy", "Premium Economy", "Business", "First"</summary>
    public string CabinClass    { get; set; } = string.Empty;

    /// <summary>"one-way" veya "round-trip"</summary>
    public string TripType      { get; set; } = string.Empty;

    public int     PassengerCount  { get; set; } = 1;
    public DateOnly DepartureDate  { get; set; }
    public DateOnly? ReturnDate    { get; set; }

    /// <summary>Seçilen koltuk kodu. Örn: "3C". Seçilmemişse null.</summary>
    public string? SelectedSeat     { get; set; }

    /// <summary>"Standard", "Window", "Aisle", "Middle", "ExtraLegroom"</summary>
    public string? SelectedSeatType { get; set; }

    /// <summary>Seçilen bagaj option ID'si. Örn: "bag_20"</summary>
    public int? BaggageOptionId    { get; set; }

    /// <summary>Seçilen yemek option ID'si. Örn: meal_vegetarian</summary>
    public int? MealOptionId       { get; set; }

    /// <summary>Seçilen yardım option ID'si. Örn: assist_wheelchair</summary>
    public int? AssistanceOptionId { get; set; }
}
