using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.DTOs.Countries;
using Eiphorus.Application.DTOs.Extras;
using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using TimeZoneConverter;

namespace Eiphorus.Application.Mapping;

/// <summary>
/// Entity → DTO dönüşüm profili.
/// AutoMapper veya manuel mapping kullanılabilir.
/// Şu an manuel extension method yapısı ile hazır tutulmuştur.
/// AutoMapper entegrasyonu ilerleyen aşamada eklenecek.
/// </summary>
public static class MappingProfile
{
    // ──────────────────────────────────────────
    // Timezone helper
    // ──────────────────────────────────────────

    /// <summary>
    /// Compute the UTC offset in fractional hours for an IANA time zone ID
    /// at the current moment (DST aware).
    /// Returns 0 for null/empty/unknown IDs rather than throwing.
    /// </summary>
    private static decimal GetCurrentUtcOffset(string? ianaTimeZoneId)
    {
        if (string.IsNullOrWhiteSpace(ianaTimeZoneId)) return 0m;

        // "Asia/Abu_Dhabi" is used as a display alias for AUH airport.
        // It is not a real IANA ID — map it to Asia/Dubai (same UTC+4, no DST).
        var resolvedId = ianaTimeZoneId == "Asia/Abu_Dhabi"
            ? "Asia/Dubai"
            : ianaTimeZoneId;

        try
        {
            var tz = TZConvert.GetTimeZoneInfo(resolvedId);
            var offset = tz.GetUtcOffset(DateTime.UtcNow);
            return (decimal)offset.TotalHours;
        }
        catch
        {
            return 0m;
        }
    }

    /// <summary>
    /// Calculate arrival date using timezone-aware UTC conversion.
    /// 
    /// Process:
    /// 1. Combine departure date + time in departure timezone
    /// 2. Convert to UTC
    /// 3. Add duration minutes
    /// 4. Convert to arrival timezone
    /// 5. Extract arrival date
    /// 
    /// This correctly handles flights that:
    /// - Arrive on the same local date despite earlier clock time (e.g. GYD 16:00 → LHR 14:00)
    /// - Actually cross midnight and arrive the next day
    /// - Cross timezone boundaries
    /// </summary>
    public static DateOnly CalculateArrivalDate(
        DateOnly departureDate,
        TimeOnly departureTime,
        int durationMinutes,
        string? departureTimeZoneId,
        string? arrivalTimeZoneId)
    {
        // Fallback: if timezone info missing, use simple time comparison (old logic)
        if (string.IsNullOrWhiteSpace(departureTimeZoneId) || 
            string.IsNullOrWhiteSpace(arrivalTimeZoneId))
        {
            // Legacy calculation: assumes same timezone or no timezone data
            var arrivalTime = departureTime.AddMinutes(durationMinutes);
            var daysCrossed = (departureTime.ToTimeSpan().TotalMinutes + durationMinutes) / 1440;
            return departureDate.AddDays((int)daysCrossed);
        }

        try
        {
            // Resolve IANA timezone IDs
            var depTzId = departureTimeZoneId == "Asia/Abu_Dhabi" ? "Asia/Dubai" : departureTimeZoneId;
            var arrTzId = arrivalTimeZoneId == "Asia/Abu_Dhabi" ? "Asia/Dubai" : arrivalTimeZoneId;

            var departureTz = TZConvert.GetTimeZoneInfo(depTzId);
            var arrivalTz = TZConvert.GetTimeZoneInfo(arrTzId);

            // 1. Create departure local datetime (unspecified kind)
            var departureLocal = departureDate.ToDateTime(departureTime);

            // 2. Convert departure local time to UTC
            var departureUtc = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(departureLocal, DateTimeKind.Unspecified),
                departureTz
            );

            // 3. Add flight duration
            var arrivalUtc = departureUtc.AddMinutes(durationMinutes);

            // 4. Convert UTC to arrival timezone
            var arrivalLocal = TimeZoneInfo.ConvertTimeFromUtc(arrivalUtc, arrivalTz);

            // 5. Extract arrival date
            return DateOnly.FromDateTime(arrivalLocal);
        }
        catch
        {
            // Fallback on exception: use simple calculation
            var arrivalTime = departureTime.AddMinutes(durationMinutes);
            var daysCrossed = (departureTime.ToTimeSpan().TotalMinutes + durationMinutes) / 1440;
            return departureDate.AddDays((int)daysCrossed);
        }
    }

    /// <summary>
    /// Extension method: Calculate arrival date for a Flight entity.
    /// Uses the flight's departure/arrival airport timezone IDs.
    /// </summary>
    public static DateOnly CalculateArrivalDate(this Flight flight)
    {
        return CalculateArrivalDate(
            flight.FlightDate,
            flight.DepartureTime,
            flight.DurationMinutes,
            flight.DepartureAirport?.TimeZoneId,
            flight.ArrivalAirport?.TimeZoneId
        );
    }
    // ──────────────────────────────────────────
    // Airport
    // ──────────────────────────────────────────

    public static AirportResponse ToResponse(this Airport airport, string language = "en", IEnumerable<Flight>? allFlights = null)
    {
        var lang = language?.ToLower() ?? "en";
        
        // Calculate flight counts if flights are provided
        int totalFlightCount = 0;
        int plannedFlightCount = 0;
        int inProgressFlightCount = 0;
        
        if (allFlights != null)
        {
            // Find all flights associated with this airport (avoiding double-counting)
            var associatedFlights = allFlights
                .Where(f => 
                    f.DepartureAirportId == airport.Id ||
                    f.ArrivalAirportId == airport.Id ||
                    f.ReturnDepartureAirportId == airport.Id ||
                    f.ReturnArrivalAirportId == airport.Id)
                .Distinct()
                .ToList();
            
            // DEBUG: Log airport and associated flights
            Console.WriteLine($"[AIRPORT DEBUG] Airport: {airport.Code} (ID: {airport.Id})");
            Console.WriteLine($"[AIRPORT DEBUG] Associated flights count: {associatedFlights.Count}");
            foreach (var flight in associatedFlights)
            {
                Console.WriteLine($"[AIRPORT DEBUG]   - Flight {flight.FlightNumber} (ID: {flight.Id}), Status: {flight.Status}, " +
                    $"Departure: {flight.DepartureAirportId}, Arrival: {flight.ArrivalAirportId}, " +
                    $"ReturnDeparture: {flight.ReturnDepartureAirportId}, ReturnArrival: {flight.ReturnArrivalAirportId}");
            }
            
            // Total flights = all non-cancelled flights
            totalFlightCount = associatedFlights.Count(f => f.Status != FlightStatus.Cancelled);
            
            // Planned flights = only flights with Scheduled status
            plannedFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Scheduled);
            
            // In-progress flights = only flights with Departed status
            inProgressFlightCount = associatedFlights.Count(f => f.Status == FlightStatus.Departed);
            
            Console.WriteLine($"[AIRPORT DEBUG] {airport.Code} -> Total: {totalFlightCount}, Planned: {plannedFlightCount}, In-Progress: {inProgressFlightCount}");
            Console.WriteLine($"[AIRPORT DEBUG] {airport.Code} -> Status breakdown:");
            foreach (var flight in associatedFlights)
            {
                Console.WriteLine($"[AIRPORT DEBUG]   {flight.FlightNumber}: Status={flight.Status} (enum value={(int)flight.Status})");
            }
        }
        
        return new AirportResponse
        {
            Id = airport.Id,
            Code = airport.Code,
            Name = lang switch
            {
                "az" => airport.NameAz,
                "ru" => airport.NameRu,
                _ => airport.NameEn
            },
            City = lang switch
            {
                "az" => airport.CityAz,
                "ru" => airport.CityRu,
                _ => airport.CityEn
            },
            Country = lang switch
            {
                "az" => airport.CountryAz,
                "ru" => airport.CountryRu,
                _ => airport.CountryEn
            },
            TimeZoneId    = airport.TimeZoneId,
            UtcOffsetHours = GetCurrentUtcOffset(airport.TimeZoneId),
            FlightCount = totalFlightCount,
            PlannedFlightCount = plannedFlightCount,
            InProgressFlightCount = inProgressFlightCount,
            IsActive = plannedFlightCount > 0 || inProgressFlightCount > 0
        };
    }

    // ──────────────────────────────────────────
    // Country
    // ──────────────────────────────────────────

    public static CountryResponse ToResponse(this Country country) => new()
    {
        Id        = country.Id,
        Code      = country.Code,
        PhoneCode = country.PhoneCode
    };

    // ──────────────────────────────────────────
    // ExtraOption
    // ──────────────────────────────────────────

    public static ExtraOptionResponse ToResponse(this ExtraOption extra) => new()
    {
        Id          = extra.Id,
        Category    = extra.Category.ToString(),
        Title       = extra.Title,
        Description = extra.Description,
        Price       = extra.Price
    };

    // ──────────────────────────────────────────
    // Seat
    // ──────────────────────────────────────────

    public static SeatResponse ToResponse(this Seat seat) => new()
    {
        Id         = seat.Id,
        Row        = seat.Row,
        Letter     = seat.Letter,
        SeatCode   = seat.SeatCode,
        CabinClass = seat.CabinClass.ToString(),
        SeatType   = seat.SeatType.ToString(),
        Status     = seat.Status.ToString(),
        ExtraPrice = seat.ExtraPrice
    };

    // ──────────────────────────────────────────
    // Aircraft
    // ──────────────────────────────────────────

    public static AircraftResponse ToResponse(this Aircraft aircraft) => new()
    {
        Id    = aircraft.Id,
        Model = aircraft.Model,
        Cabins = aircraft.Cabins.Select(c => c.ToCabinDto()).ToList()
    };

    public static AircraftCabinDto ToCabinDto(this AircraftCabin cabin) => new()
    {
        CabinClass   = cabin.CabinClass.ToString(),
        Layout       = cabin.Layout,
        Rows         = cabin.Rows,
        // JSON parse işlemleri Infrastructure/Service katmanında yapılacak
        SeatLetters  = new List<string>(),
        WindowSeats  = new List<string>(),
        AisleSeats   = new List<string>(),
        MiddleSeats  = new List<string>()
    };

    // ──────────────────────────────────────────
    // Flight
    // ──────────────────────────────────────────

    public static FlightResponse ToResponse(this Flight flight, decimal selectedClassPrice = 0)
    {
        // Calculate arrival date using timezone-aware UTC conversion
        var arrivalDate = flight.CalculateArrivalDate();

        // ── Return leg (Round Trip only) ─────────────────────────────
        ReturnLegDto? returnLeg = null;
        if (flight.ReturnFlightDate.HasValue
            && flight.ReturnDepartureTime.HasValue
            && flight.ReturnArrivalTime.HasValue
            && flight.ReturnDepartureAirport is not null
            && flight.ReturnArrivalAirport   is not null)
        {
            var retDepTime = flight.ReturnDepartureTime.Value;
            var retArrTime = flight.ReturnArrivalTime.Value;
            var retDate    = flight.ReturnFlightDate.Value;
            
            // Calculate return arrival date using timezone-aware conversion
            var retArrDate = CalculateArrivalDate(
                retDate,
                retDepTime,
                flight.ReturnDurationMinutes ?? 0,
                flight.ReturnDepartureAirport.TimeZoneId,
                flight.ReturnArrivalAirport.TimeZoneId
            );

            returnLeg = new ReturnLegDto
            {
                FlightDate   = retDate.ToString("yyyy-MM-dd"),
                ArrivalDate  = retArrDate.ToString("yyyy-MM-dd"),
                From         = flight.ReturnDepartureAirport.Code,
                To           = flight.ReturnArrivalAirport.Code,
                DepartureTime   = retDepTime.ToString("HH:mm"),
                ArrivalTime     = retArrTime.ToString("HH:mm"),
                DurationMinutes = flight.ReturnDurationMinutes ?? 0,
                DepartureUtcOffset  = GetCurrentUtcOffset(flight.ReturnDepartureAirport.TimeZoneId),
                ArrivalUtcOffset    = GetCurrentUtcOffset(flight.ReturnArrivalAirport.TimeZoneId),
                DepartureTimeZoneId = flight.ReturnDepartureAirport.TimeZoneId,
                ArrivalTimeZoneId   = flight.ReturnArrivalAirport.TimeZoneId
            };
        }

        return new FlightResponse
        {
            Id           = flight.Id,
            Airline      = flight.Airline,
            FlightNumber = flight.FlightNumber,
            FlightDate   = flight.FlightDate.ToString("yyyy-MM-dd"),
            ArrivalDate  = arrivalDate.ToString("yyyy-MM-dd"),
            Aircraft     = flight.Aircraft?.Model ?? string.Empty,
            Stops        = flight.Stops,
            Status       = flight.Status.ToString(),
            SelectedClassPrice = selectedClassPrice,
            AvailableSeats = flight.AvailableSeats,
            TotalSeats     = flight.TotalSeats,

            // Compute DST-aware UTC offsets from the airport IANA time zone IDs.
            // Navigation properties are always Included by FlightRepository queries.
            DepartureUtcOffset  = flight.DepartureAirport is not null
                ? GetCurrentUtcOffset(flight.DepartureAirport.TimeZoneId)
                : (decimal?)null,
            ArrivalUtcOffset    = flight.ArrivalAirport is not null
                ? GetCurrentUtcOffset(flight.ArrivalAirport.TimeZoneId)
                : (decimal?)null,
            DepartureTimeZoneId = flight.DepartureAirport?.TimeZoneId,
            ArrivalTimeZoneId   = flight.ArrivalAirport?.TimeZoneId,

            ReturnLeg = returnLeg,

            Route = new FlightRouteDto
            {
                From = flight.RouteFrom,
                To   = flight.RouteTo
            },

            Schedule = new FlightScheduleDto
            {
                DepartureTime   = flight.DepartureTime.ToString("HH:mm"),
                ArrivalTime     = flight.ArrivalTime.ToString("HH:mm"),
                DurationMinutes = flight.DurationMinutes
            },

            Prices = new FlightPriceDto
            {
                Currency       = flight.PriceCurrency,
                Economy        = flight.PriceEconomy,
                PremiumEconomy = flight.PricePremiumEconomy,
                Business       = flight.PriceBusiness,
                First          = flight.PriceFirst
            }
        };
    }
}
