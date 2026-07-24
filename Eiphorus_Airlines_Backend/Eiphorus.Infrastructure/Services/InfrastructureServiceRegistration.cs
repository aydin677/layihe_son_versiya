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
        services.AddScoped<IFlightRepository,  FlightRepository>();
        services.AddScoped<ISeatRepository,    SeatRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IChatRepository,    ChatRepository>();

        // Generic repositories (Airport, Country, Aircraft, ExtraOption, ContactMessage)
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        return services;
    }
}
