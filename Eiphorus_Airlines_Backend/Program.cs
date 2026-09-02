using System.Text;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Services;
using Eiphorus.Infrastructure.Services;
using Eiphorus_Airlines.Hubs;
using Eiphorus_Airlines.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ── Katman kayıtları (Onion Architecture) ────────────────────
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructure(builder.Configuration);

// ── HTTP Context Accessor for Application layer ──────────────
builder.Services.AddHttpContextAccessor();

// ── JWT Authentication ────────────────────────────────────────
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtSecret  = jwtSection["Secret"] ?? throw new InvalidOperationException("JWT Secret missing.");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer           = true,
        ValidateAudience         = true,
        ValidateLifetime         = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer              = jwtSection["Issuer"],
        ValidAudience            = jwtSection["Audience"],
        IssuerSigningKey         = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew                = TimeSpan.Zero
    };

    // ── Allow JWT via query-string for SignalR WebSocket ──────
    // SignalR cannot send Authorization headers during WS upgrade,
    // so the client passes the token as ?access_token=<jwt>.
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = ctx =>
        {
            var token = ctx.Request.Query["access_token"];
            var path  = ctx.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(token) && path.StartsWithSegments("/hubs/seat"))
                ctx.Token = token;
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// ── CORS ─────────────────────────────────────────────────────
// SignalR WebSocket requires AllowCredentials() + explicit origin.
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy
            .SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());   // required for SignalR
});

// ── SignalR ───────────────────────────────────────────────────
builder.Services.AddSignalR(opts =>
{
    opts.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

// Bridges ISeatBroadcaster → IHubContext<SeatHub> without circular deps
builder.Services.AddScoped<ISeatBroadcaster, SignalRSeatBroadcaster>();

// ── Controllers + Swagger ─────────────────────────────────────
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // Preserve Unicode characters (Azerbaijani: ə, ı, ö, ü, ç, ş, ğ)
        // Prevent JSON escaping of non-ASCII characters
        options.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title       = "Eiphorus Airlines API",
        Version     = "v1",
        Description = "Eiphorus Airlines rezervasyon sistemi REST API"
    });

    // Custom schema ID to prevent conflicts
    options.CustomSchemaIds(type => type.FullName);

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "Bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "JWT token: Bearer {token}"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id   = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// ── Build ─────────────────────────────────────────────────────
var app = builder.Build();

// ── Seed Identity Roles & Administrator User ──────────────────
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<Microsoft.AspNetCore.Identity.RoleManager<
            Microsoft.AspNetCore.Identity.IdentityRole>>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<
            Eiphorus.Domain.Entities.AppUser>>();

    foreach (var role in new[] { "Passenger", "Admin" })
    {
        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new Microsoft.AspNetCore.Identity.IdentityRole(role));
    }

    // ── Seed Administrator User ──────────────────────────────
    var adminEmail = "eiphorus.airlines@gmail.com";
    var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
    
    if (existingAdmin == null)
    {
        var adminUser = new Eiphorus.Domain.Entities.AppUser
        {
            ParticipantNumber      = "EP-11111111",
            UserName               = "EP-11111111",
            Email                  = adminEmail,
            NormalizedEmail        = adminEmail.ToUpper(),
            NormalizedUserName     = "EP-11111111",
            FirstName              = "Eiphorus Airlines",
            LastName               = "Admin",
            PhoneNumber            = "+994508252092",
            PhoneCountryCode       = "AZ",
            Gender                 = Eiphorus.Domain.Enums.Gender.Male,
            EmailConfirmed         = true,
            BirthDate              = new DateOnly(1990, 1, 1),
            DocumentType           = Eiphorus.Domain.Enums.DocumentType.Passport,
            DocumentNumber         = string.Empty,
            ExpiryDate             = new DateOnly(2099, 12, 31),
            CitizenshipCountryCode = string.Empty,
            CreatedAt              = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(adminUser, "Salam123_");
        
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            logger.LogInformation(
                "Administrator user created: {Email} | Participant: {PartNo} | Phone: {Phone}",
                adminEmail, adminUser.ParticipantNumber, adminUser.PhoneNumber);
        }
    }

    // ── Generate Seat rows for every flight from AircraftCabin data ──
    // Runs once; skips flights that already have seats.
    var seeder = scope.ServiceProvider.GetRequiredService<Eiphorus.Application.Interfaces.ISeatSeedingService>();
    await seeder.SeedAsync();
}

// ── Middleware pipeline ───────────────────────────────────────
app.UseCors("FrontendPolicy");

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Eiphorus Airlines API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// ── SignalR hub ───────────────────────────────────────────────
app.MapHub<SeatHub>("/hubs/seat");

// ── Configure graceful shutdown ──────────────────────────────
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStopping.Register(() =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Application is stopping gracefully...");
});

lifetime.ApplicationStopped.Register(() =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Application has stopped.");
});

app.Run();
