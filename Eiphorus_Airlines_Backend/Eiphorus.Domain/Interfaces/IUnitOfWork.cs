namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Unit of Work pattern.
/// Tüm repository değişikliklerini tek bir transaction'da veritabanına yansıtır.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
