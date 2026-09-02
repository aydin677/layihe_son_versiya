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
    private readonly IUnitOfWork _unitOfWork;

    public ExtraService(
        IRepository<ExtraOption> extraRepository,
        IUnitOfWork unitOfWork)
    {
        _extraRepository = extraRepository;
        _unitOfWork = unitOfWork;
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

    public async Task<ExtraOptionResponse?> UpdateExtraPriceAsync(
        int id,
        decimal price,
        CancellationToken cancellationToken = default)
    {
        if (price < 0)
            throw new ArgumentException("Price cannot be negative");

        var extra = await _extraRepository.GetByIdAsync(id, cancellationToken);
        if (extra == null)
            return null;

        extra.Price = price;
        _extraRepository.Update(extra);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return extra.ToResponse();
    }
}
