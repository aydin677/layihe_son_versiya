namespace Eiphorus.Application.DTOs.Bookings;

/// <summary>
/// Rezervasyon yanıt DTO'su. Checkout sayfasında gösterilen tüm bilgileri içerir.
/// </summary>
public class BookingResponse
{
    public int    Id               { get; set; }
    public string BookingReference { get; set; } = string.Empty;
    public string Status           { get; set; } = string.Empty;

    // Yolcu
    public string PassengerFullName { get; set; } = string.Empty;
    public int    PassengerCount    { get; set; }

    // Uçuş
    public string Airline       { get; set; } = string.Empty;
    public string FlightNumber  { get; set; } = string.Empty;
    public string From          { get; set; } = string.Empty;
    public string To            { get; set; } = string.Empty;
    public string Aircraft      { get; set; } = string.Empty;
    public string CabinClass    { get; set; } = string.Empty;
    public string TripType      { get; set; } = string.Empty;
    public string DepartureDate { get; set; } = string.Empty;
    public string? ReturnDate   { get; set; }

    // Koltuk
    public string? SelectedSeat     { get; set; }
    public string? SelectedSeatType { get; set; }

    // Ekstralar
    public BookingExtraDto? Baggage    { get; set; }
    public BookingExtraDto? Meal       { get; set; }
    public BookingExtraDto? Assistance { get; set; }

    // Fiyatlar
    public decimal TicketPrice { get; set; }
    public decimal ExtrasTotal { get; set; }
    public decimal GrandTotal  { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class BookingExtraDto
{
    public int     Id    { get; set; }
    public string  Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
