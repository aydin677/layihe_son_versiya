using Eiphorus.Application.DTOs.Flights;

namespace Eiphorus.Application.Validators;

/// <summary>
/// FlightSearchRequest için temel doğrulama kuralları.
/// </summary>
public static class FlightSearchRequestValidator
{
    public static IEnumerable<string> Validate(FlightSearchRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.FromCode))
            errors.Add("Departure airport code is required.");

        if (string.IsNullOrWhiteSpace(request.ToCode))
            errors.Add("Destination airport code is required.");

        if (request.FromCode.Equals(request.ToCode, StringComparison.OrdinalIgnoreCase))
            errors.Add("Departure and destination airports cannot be the same.");

        if (request.DepartureDate == default)
            errors.Add("Departure date is required.");

        if (request.DepartureDate < DateOnly.FromDateTime(DateTime.UtcNow.Date))
            errors.Add("Departure date cannot be in the past.");

        if (request.TripType == "round-trip" && request.ReturnDate == null)
            errors.Add("Return date is required for round-trip flights.");

        if (request.ReturnDate.HasValue && request.ReturnDate.Value < request.DepartureDate)
            errors.Add("Return date cannot be before departure date.");

        if (request.Passengers < 1 || request.Passengers > 9)
            errors.Add("Passenger count must be between 1 and 9.");

        if (string.IsNullOrWhiteSpace(request.TravelClass))
            errors.Add("Travel class is required.");

        return errors;
    }
}
