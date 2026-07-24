using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.DTOs.Airports;
using Eiphorus.Application.DTOs.Bookings;
using Eiphorus.Application.DTOs.Countries;
using Eiphorus.Application.DTOs.Extras;
using Eiphorus.Application.DTOs.Flights;
using Eiphorus.Application.DTOs.Seats;
using Eiphorus.Domain.Entities;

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
    // Airport
    // ──────────────────────────────────────────

    public static AirportResponse ToResponse(this Airport airport) => new()
    {
        Id      = airport.Id,
        Code    = airport.Code,
        Airport = airport.Name,
        City    = airport.City,
        Country = airport.Country
    };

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

    public static FlightResponse ToResponse(this Flight flight, decimal selectedClassPrice = 0) => new()
    {
        Id           = flight.Id,
        Airline      = flight.Airline,
        FlightNumber = flight.FlightNumber,
        Aircraft     = flight.Aircraft?.Model ?? string.Empty,
        Stops        = flight.Stops,
        Status       = flight.Status.ToString(),
        SelectedClassPrice = selectedClassPrice,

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
