using Eiphorus.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace Eiphorus.Application.Services;

/// <summary>
/// Application katmanının tüm servis kayıtları.
/// Program.cs'de: builder.Services.AddApplicationServices();
/// </summary>
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
    {
        services.AddScoped<IAuthService,     AuthService>();
        services.AddScoped<IFlightService,   FlightService>();
        services.AddScoped<IAirportService,  AirportService>();
        services.AddScoped<IAircraftService, AircraftService>();
        services.AddScoped<ISeatService,     SeatService>();
        services.AddScoped<IExtraService,    ExtraService>();
        services.AddScoped<IBookingService,  BookingService>();
        services.AddScoped<ICountryService,  CountryService>();
        services.AddScoped<IContactService,  ContactService>();
        services.AddScoped<IChatService,     ChatService>();

        return services;
    }
}
