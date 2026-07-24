using Eiphorus.Application.DTOs.Bookings;

namespace Eiphorus.Application.Validators;

/// <summary>
/// CreateBookingRequest için temel doğrulama kuralları.
/// </summary>
public static class CreateBookingRequestValidator
{
    public static IEnumerable<string> Validate(CreateBookingRequest request)
    {
        var errors = new List<string>();

        if (request.FlightId <= 0)
            errors.Add("A valid flight is required.");

        if (string.IsNullOrWhiteSpace(request.CabinClass))
            errors.Add("Cabin class is required.");

        if (string.IsNullOrWhiteSpace(request.TripType))
            errors.Add("Trip type is required.");

        if (request.PassengerCount < 1 || request.PassengerCount > 9)
            errors.Add("Passenger count must be between 1 and 9.");

        if (request.DepartureDate == default)
            errors.Add("Departure date is required.");

        if (request.TripType == "round-trip" && request.ReturnDate == null)
            errors.Add("Return date is required for round-trip bookings.");

        return errors;
    }
}
