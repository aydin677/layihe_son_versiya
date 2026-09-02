using System.Text;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace Eiphorus.Infrastructure.AI;

/// <summary>
/// Builds dynamic knowledge context from database for AI chatbot.
/// Fetches real-time data: flights, airports, baggage policy, cancellation policy, user bookings.
/// </summary>
public class KnowledgeContextBuilder : IKnowledgeContextBuilder
{
    private readonly IFlightRepository _flightRepository;
    private readonly IRepository<Domain.Entities.Airport> _airportRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly ISystemSettingsRepository _systemSettingsRepository;
    private readonly ILogger<KnowledgeContextBuilder> _logger;

    public KnowledgeContextBuilder(
        IFlightRepository flightRepository,
        IRepository<Domain.Entities.Airport> airportRepository,
        IBookingRepository bookingRepository,
        ISystemSettingsRepository systemSettingsRepository,
        ILogger<KnowledgeContextBuilder> logger)
    {
        _flightRepository = flightRepository;
        _airportRepository = airportRepository;
        _bookingRepository = bookingRepository;
        _systemSettingsRepository = systemSettingsRepository;
        _logger = logger;
    }

    public async Task<string> BuildKnowledgeContextAsync(string? userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Building knowledge context for user {UserId}", userId ?? "anonymous");
        
        try
        {
            var context = new StringBuilder();

            context.AppendLine("=== AIRLINE INFORMATION ===");
            context.AppendLine("Airline Name: Eiphorus Airlines");
            context.AppendLine("Description: A modern international airline offering flights to major destinations worldwide.");
            context.AppendLine("Website: https://eiphorus-airlines.com");
            context.AppendLine("Support: Available 24/7 via chat and contact form");
            context.AppendLine();

            // Fetch system settings
            _logger.LogInformation("Fetching system settings");
            var settings = await _systemSettingsRepository.GetSettingsAsync(cancellationToken);
            
            context.AppendLine("=== SYSTEM SETTINGS ===");
            context.AppendLine($"Default Currency: {settings.DefaultCurrency}");
            context.AppendLine($"Default Language: {settings.DefaultLanguage}");
            context.AppendLine($"Check-in opens: 24 hours before departure");
            context.AppendLine($"Cancellation after check-in allowed: {settings.AllowCancellationAfterCheckin}");
            context.AppendLine($"Cancellation under 3 hours allowed: {settings.AllowCancellationUnder3h}");
            context.AppendLine();

            // Fetch available airports
            _logger.LogInformation("Fetching airports");
            var airports = await _airportRepository.GetAllAsync(cancellationToken);
            context.AppendLine("=== AVAILABLE AIRPORTS ===");
            foreach (var airport in airports.Take(20))
            {
                context.AppendLine($"- {airport.Code} ({airport.NameEn}): {airport.CityEn}, {airport.CountryEn}");
            }
            context.AppendLine();

            // Fetch upcoming flights (flights with Scheduled or Delayed status)
            _logger.LogInformation("Fetching upcoming flights from database");
            var upcomingFlights = await _flightRepository.GetFlightsByStatusAsync(Domain.Enums.FlightStatus.Scheduled, cancellationToken);
            var delayedFlights = await _flightRepository.GetFlightsByStatusAsync(Domain.Enums.FlightStatus.Delayed, cancellationToken);
            
            _logger.LogInformation("Found {ScheduledCount} scheduled and {DelayedCount} delayed flights", 
                upcomingFlights.Count(), delayedFlights.Count());
            
            var allUpcomingFlights = upcomingFlights.Concat(delayedFlights)
                .Where(f => f.FlightDate >= DateOnly.FromDateTime(DateTime.UtcNow) && 
                           f.FlightDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddDays(7)))
                .OrderBy(f => f.FlightDate)
                .ThenBy(f => f.DepartureTime);
                
            context.AppendLine("=== AVAILABLE FLIGHTS (Next 7 Days) ===");
            var flightCount = 0;
            foreach (var flight in allUpcomingFlights.Take(30))
            {
                try
                {
                    var departureCode = flight.DepartureAirport?.Code ?? "???";
                    var arrivalCode = flight.ArrivalAirport?.Code ?? "???";
                    context.AppendLine($"- {flight.FlightNumber}: {departureCode} → {arrivalCode}");
                    context.AppendLine($"  Date: {flight.FlightDate:yyyy-MM-dd}, Departure: {flight.DepartureTime}, Arrival: {flight.ArrivalTime}");
                    context.AppendLine($"  Status: {flight.Status}, Available Seats: {flight.AvailableSeats}");
                    flightCount++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error formatting flight {FlightNumber}", flight.FlightNumber);
                }
            }
            _logger.LogInformation("Added {FlightCount} flights to knowledge context", flightCount);
            context.AppendLine();

            // Cabin classes and pricing
            context.AppendLine("=== CABIN CLASSES ===");
            context.AppendLine("- Economy: Standard seating with basic amenities");
            context.AppendLine("- Business: Extra legroom, priority boarding, premium meals");
            context.AppendLine("- First: Maximum comfort, private seating, luxury service");
            context.AppendLine();

            // Baggage policy
            context.AppendLine("=== BAGGAGE POLICY ===");
            context.AppendLine("Carry-on:");
            context.AppendLine("- 1 piece allowed per passenger");
            context.AppendLine("- Maximum weight: 8 kg");
            context.AppendLine("- Maximum dimensions: 55cm x 40cm x 20cm");
            context.AppendLine();
            context.AppendLine("Checked Baggage:");
            context.AppendLine("- Economy: 1 piece (20 kg) - can be added during booking");
            context.AppendLine("- Business: 2 pieces (30 kg each) - included");
            context.AppendLine("- First: 3 pieces (32 kg each) - included");
            context.AppendLine("- Excess baggage fees apply for additional or overweight bags");
            context.AppendLine();

            // Cancellation and refund policy
            context.AppendLine("=== CANCELLATION & REFUND POLICY ===");
            context.AppendLine("Refund is calculated based on time until departure:");
            context.AppendLine("- More than 7 days before departure: 100% of ticket fare refunded");
            context.AppendLine("- Between 24 hours and 7 days: 80% of ticket fare refunded");
            context.AppendLine("- Between 3 hours and 24 hours: 50% of ticket fare refunded");
            context.AppendLine("- Less than 3 hours before departure: Cancellation not allowed (unless special policy applies)");
            context.AppendLine("- After online check-in completed: Cancellation not allowed (unless special policy applies)");
            context.AppendLine("Note: Refunds apply ONLY to ticket fare. Seat surcharges and extras are non-refundable.");
            context.AppendLine("Refunds are processed within 5-10 business days to original payment method.");
            context.AppendLine();

            // Seat selection
            context.AppendLine("=== SEAT SELECTION ===");
            context.AppendLine("Available during booking process:");
            context.AppendLine("- Window seats: Great views, no aisle access");
            context.AppendLine("- Aisle seats: Easy access to aisle, no window");
            context.AppendLine("- Standard seats: Regular seating throughout the aircraft");
            context.AppendLine("- Some premium seats (extra legroom, front rows) may have additional fees");
            context.AppendLine("- Visual seat map is provided during selection");
            context.AppendLine();

            // Meal options
            context.AppendLine("=== IN-FLIGHT MEALS ===");
            context.AppendLine("Meal service available on all flights:");
            context.AppendLine("- Standard meal");
            context.AppendLine("- Vegetarian meal");
            context.AppendLine("- Vegan meal");
            context.AppendLine("- Halal meal");
            context.AppendLine("- Kosher meal");
            context.AppendLine("- Special dietary meals (gluten-free, low-sodium, etc.)");
            context.AppendLine("Meals must be selected during booking.");
            context.AppendLine();

            // Check-in process
            context.AppendLine("=== ONLINE CHECK-IN ===");
            context.AppendLine("- Opens 24 hours before departure");
            context.AppendLine("- Access via 'Check-in' section on website");
            context.AppendLine("- Enter your booking reference");
            context.AppendLine("- After successful check-in, download boarding pass");
            context.AppendLine("- Check-in is required before boarding");
            context.AppendLine();

            // Payment methods
            context.AppendLine("=== PAYMENT METHODS ===");
            context.AppendLine("Accepted payment methods:");
            context.AppendLine("- Visa");
            context.AppendLine("- MasterCard");
            context.AppendLine("All transactions are secured with SSL encryption and processed via Stripe.");
            context.AppendLine();

            // Account management
            context.AppendLine("=== ACCOUNT MANAGEMENT ===");
            context.AppendLine("Registration:");
            context.AppendLine("- Create an account to manage bookings");
            context.AppendLine("- Receive a unique Participant Code (format: EP-XXXXXXXX)");
            context.AppendLine("- Use email and password to log in");
            context.AppendLine();
            context.AppendLine("Login:");
            context.AppendLine("- Go to 'Login' page");
            context.AppendLine("- Enter email and password");
            context.AppendLine("- Or enter Participant Code and password");
            context.AppendLine();
            context.AppendLine("Forgot Password:");
            context.AppendLine("- Click 'Forgot Password' on login page");
            context.AppendLine("- Enter your email address");
            context.AppendLine("- Follow the reset link sent to your email");
            context.AppendLine();

            // User-specific information
            if (!string.IsNullOrWhiteSpace(userId))
            {
                _logger.LogInformation("Fetching bookings for user {UserId}", userId);
                
                try
                {
                    var userBookings = await _bookingRepository.GetByUserIdAsync(userId, cancellationToken);
                    
                    if (userBookings.Any())
                    {
                        context.AppendLine("=== USER'S BOOKINGS ===");
                        var bookingCount = 0;
                        foreach (var booking in userBookings.Take(10))
                        {
                            try
                            {
                                var departureCode = booking.Flight?.DepartureAirport?.Code ?? "???";
                                var arrivalCode = booking.Flight?.ArrivalAirport?.Code ?? "???";
                                
                                context.AppendLine($"Booking Reference: {booking.BookingReference}");
                                context.AppendLine($"  Status: {booking.Status}");
                                context.AppendLine($"  Flight: {booking.Flight?.FlightNumber ?? "N/A"}");
                                context.AppendLine($"  Route: {departureCode} → {arrivalCode}");
                                context.AppendLine($"  Departure Date: {booking.DepartureDate:yyyy-MM-dd}");
                                context.AppendLine($"  Cabin Class: {booking.CabinClass}");
                                context.AppendLine($"  Total Price: {booking.GrandTotal:F2} USD");
                                context.AppendLine($"  Selected Seats: {booking.SelectedSeat ?? "None"}");
                                context.AppendLine();
                                bookingCount++;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error formatting booking {BookingRef}", booking.BookingReference);
                            }
                        }
                        _logger.LogInformation("Added {BookingCount} bookings to knowledge context", bookingCount);
                    }
                    else
                    {
                        context.AppendLine("=== USER'S BOOKINGS ===");
                        context.AppendLine("This user has no bookings yet.");
                        context.AppendLine();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error fetching user bookings for {UserId}", userId);
                    context.AppendLine("=== USER'S BOOKINGS ===");
                    context.AppendLine("Unable to load booking information at this time.");
                    context.AppendLine();
                }
            }

            context.AppendLine("=== CONTACT & SUPPORT ===");
            context.AppendLine("24/7 Customer Support available via:");
            context.AppendLine("- Live chat (this chatbot)");
            context.AppendLine("- Contact form on website");
            context.AppendLine("- Support page: https://eiphorus-airlines.com/support");
            context.AppendLine();

            var fullContext = context.ToString();
            _logger.LogInformation("Built knowledge context ({Length} characters) for user {UserId}", fullContext.Length, userId ?? "anonymous");
            
            return fullContext;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error building knowledge context");
            return "Error loading airline information. Some information may be unavailable.";
        }
    }
}
