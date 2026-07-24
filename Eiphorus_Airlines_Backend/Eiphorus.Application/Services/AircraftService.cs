using System.Text.Json;
using Eiphorus.Application.DTOs.Aircrafts;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Eiphorus.Application.Services;

/// <summary>
/// Uçak modeli ve kabin konfigürasyonu servis implementasyonu.
/// AircraftCabin JSON sütunlarını parse ederek DTO'ya dönüştürür.
/// </summary>
public class AircraftService : IAircraftService
{
    private readonly IRepository<Aircraft> _aircraftRepository;

    public AircraftService(IRepository<Aircraft> aircraftRepository)
    {
        _aircraftRepository = aircraftRepository;
    }

    public async Task<IEnumerable<AircraftResponse>> GetAllAircraftsAsync(
        CancellationToken cancellationToken = default)
    {
        var aircrafts = await _aircraftRepository.GetAllAsync(cancellationToken);
        return aircrafts.Select(ToResponse);
    }

    public async Task<AircraftResponse?> GetAircraftByModelAsync(
        string model,
        CancellationToken cancellationToken = default)
    {
        var all = await _aircraftRepository.FindAsync(
            a => a.Model.ToLower().Replace(" ", "-") == model.ToLower(),
            cancellationToken);

        var aircraft = all.FirstOrDefault();
        return aircraft is null ? null : ToResponse(aircraft);
    }

    public async Task<AircraftResponse?> GetAircraftByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var aircraft = await _aircraftRepository.GetByIdAsync(id, cancellationToken);
        return aircraft is null ? null : ToResponse(aircraft);
    }

    // ──────────────────────────────────────────
    // Private mapper
    // ──────────────────────────────────────────
    private static AircraftResponse ToResponse(Aircraft aircraft) => new()
    {
        Id    = aircraft.Id,
        Model = aircraft.Model,
        Cabins = aircraft.Cabins.Select(c => new AircraftCabinDto
        {
            CabinClass  = c.CabinClass.ToString(),
            Layout      = c.Layout,
            Rows        = c.Rows,
            SeatLetters = ParseJson(c.SeatLettersJson),
            WindowSeats = ParseJson(c.WindowSeatsJson),
            AisleSeats  = ParseJson(c.AisleSeatsJson),
            MiddleSeats = ParseJson(c.MiddleSeatsJson)
        }).ToList()
    };

    private static List<string> ParseJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? new(); }
        catch { return new(); }
    }
}
