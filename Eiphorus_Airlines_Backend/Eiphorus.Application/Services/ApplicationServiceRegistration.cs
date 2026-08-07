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
        services.AddScoped<IAuthService,              AuthService>();
        services.AddScoped<IFlightService,            FlightService>();
        services.AddScoped<IFlightScheduleService,    FlightScheduleService>();
        services.AddScoped<IFlightGenerationService,  FlightGenerationService>();
        services.AddScoped<IAirportService,           AirportService>();
        services.AddScoped<IAircraftService,          AircraftService>();
        services.AddScoped<ISeatService,              SeatService>();
        services.AddScoped<IExtraService,             ExtraService>();
        services.AddScoped<IBookingService,           BookingService>();
        services.AddScoped<ICountryService,           CountryService>();
        services.AddScoped<IContactService,           ContactService>();
        services.AddScoped<IChatService,              ChatService>();
        services.AddScoped<IAdminService,             AdminService>();
        services.AddScoped<IExchangeRateService,      ExchangeRateService>();

        // Currency service — singleton so the in-memory rate cache is shared
        // across all requests. Registered in InfrastructureServiceRegistration
        // (see Eiphorus.Infrastructure) where IHttpClientFactory is available.
        // No registration here — handled by AddInfrastructure().


        return services;
    }
}
