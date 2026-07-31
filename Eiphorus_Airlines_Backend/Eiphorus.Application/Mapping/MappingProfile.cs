using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.DTOs.Countries;
using Eiphorus.Application.DTOs.Extras;
using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Domain.Entities;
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
    // ──────────────────────────────────────────
    // Airport
    // ──────────────────────────────────────────

    public static AirportResponse ToResponse(this Airport airport, string language = "en")
    {
        var lang = language?.ToLower() ?? "en";
        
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
            UtcOffsetHours = GetCurrentUtcOffset(airport.TimeZoneId)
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
        // Arrival date: same as departure unless the flight crosses midnight
        // (ArrivalTime < DepartureTime means we ticked past 00:00).
        var arrivalDate = flight.ArrivalTime < flight.DepartureTime
            ? flight.FlightDate.AddDays(1)
            : flight.FlightDate;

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
            var retArrDate = retArrTime < retDepTime ? retDate.AddDays(1) : retDate;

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
