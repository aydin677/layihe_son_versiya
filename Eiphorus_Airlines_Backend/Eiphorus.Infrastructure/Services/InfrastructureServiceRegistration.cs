using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Eiphorus.Infrastructure.Data;
using Eiphorus.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Eiphorus.Infrastructure.Services;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // ── DbContext ────────────────────────────────────────────
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)
            )
        );

        // ── ASP.NET Core Identity ────────────────────────────────
        services.AddIdentity<AppUser, IdentityRole>(options =>
        {
            options.Password.RequireDigit           = true;
            options.Password.RequiredLength         = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase        = false;
            options.Password.RequireLowercase        = true;
            options.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(10);
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.User.RequireUniqueEmail         = true;
            options.SignIn.RequireConfirmedEmail     = false;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        // ── Unit of Work ─────────────────────────────────────────
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // ── JWT Service ───────────────────────────────────────────
        services.AddScoped<IJwtService,   JwtService>();

        // ── Email Service ─────────────────────────────────────────
        services.AddScoped<IEmailService, EmailService>();

        // ── Repositories ─────────────────────────────────────────
        services.AddScoped<IFlightRepository,          FlightRepository>();
        services.AddScoped<IFlightScheduleRepository,  FlightScheduleRepository>();
        services.AddScoped<ISeatRepository,            SeatRepository>();
        services.AddScoped<ISeatReservationRepository, SeatReservationRepository>();
        services.AddScoped<ISeatHoldRepository,        SeatHoldRepository>();
        services.AddScoped<IBookingRepository,         BookingRepository>();
        services.AddScoped<IChatRepository,            ChatRepository>();
        services.AddScoped<ISeatTypePricingRepository, SeatTypePricingRepository>();
        services.AddScoped<IPaymentTransactionRepository, PaymentTransactionRepository>();
        services.AddScoped<ISystemSettingsRepository,  SystemSettingsRepository>();
        services.AddScoped<IExchangeRateRepository,    ExchangeRateRepository>();
        services.AddScoped<IUserHiddenBookingRepository, UserHiddenBookingRepository>();

        // Specific repository for Aircraft (includes Cabins)
        services.AddScoped<IRepository<Aircraft>,      AircraftRepository>();

        // Generic repositories (Airport, Country, ExtraOption, ContactMessage)
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        // ── Currency service ──────────────────────────────────────────────
        // Singleton: in-memory rate cache is shared across all requests.
        // Named HttpClient "ExchangeRates" is used for live provider calls.
        services.AddHttpClient("ExchangeRates");
        services.AddSingleton<ICurrencyService, CurrencyService>();

        // ── AI Provider ───────────────────────────────────────────────────
        // Select provider based on AI:Provider config value ("Gemini" or "Groq").
        // Default: Gemini
        var aiProvider = configuration["AI:Provider"] ?? "Gemini";

        if (aiProvider.Equals("Groq", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient("GroqClient", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            });
            services.AddScoped<IAIProvider, Eiphorus.Infrastructure.AI.GroqProvider>();
            services.AddLogging(); // already added but harmless
        }
        else
        {
            // Gemini (default)
            services.AddHttpClient("GeminiClient", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            });
            services.AddScoped<IAIProvider, Eiphorus.Infrastructure.AI.GeminiProvider>();
        }
        
        // Register knowledge context builder for chatbot
        services.AddScoped<IKnowledgeContextBuilder, Eiphorus.Infrastructure.AI.KnowledgeContextBuilder>();

        // ── Seat seeding service ──────────────────────────────────────────
        services.AddScoped<ISeatSeedingService, SeatSeedingService>();

        // ── Seat realtime service (SignalR + DB) ──────────────────────────
        services.AddScoped<ISeatRealtimeService, SeatRealtimeService>();

        // ── Seat hold cleanup background service ──────────────────────────
        // Sweeps expired SeatHolds every SeatHold:CleanupIntervalSeconds (default 30 s).
        // Registered as a hosted service so it starts with the application.
        services.AddHostedService<SeatHoldCleanupService>();

        // ── Payment service (fake offline simulator) ──────────────────────
        // Replace FakePaymentService with a real gateway implementation
        // (e.g. StripePaymentService) to go live — no other code changes needed.
        services.AddScoped<IPaymentService, FakePaymentService>();

        return services;
    }
}
