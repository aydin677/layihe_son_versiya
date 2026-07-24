using Eiphorus.Application.DTOs.Extras;
using Eiphorus.Application.Interfaces;
using Eiphorus.Application.Mapping;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Bagaj, yemek ve yardım seçenekleri servis implementasyonu.
/// </summary>
public class ExtraService : IExtraService
{
    private readonly IRepository<ExtraOption> _extraRepository;

    public ExtraService(IRepository<ExtraOption> extraRepository)
    {
        _extraRepository = extraRepository;
    }

    public async Task<IEnumerable<ExtraOptionResponse>> GetAllExtrasAsync(
        CancellationToken cancellationToken = default)
    {
        var extras = await _extraRepository.GetAllAsync(cancellationToken);
        return extras.Select(e => e.ToResponse());
    }

    public async Task<IEnumerable<ExtraOptionResponse>> GetExtrasByCategoryAsync(
        string category,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ExtraCategory>(category, ignoreCase: true, out var cat))
            throw new ArgumentException($"Invalid category: {category}. Valid values: Baggage, Meal, Assistance");

        var extras = await _extraRepository.FindAsync(
            e => e.Category == cat,
            cancellationToken);

        return extras.Select(e => e.ToResponse());
    }
}
