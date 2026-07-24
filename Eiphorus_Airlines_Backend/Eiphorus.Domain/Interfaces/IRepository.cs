using System.Linq.Expressions;

namespace Eiphorus.Domain.Interfaces;

/// <summary>
/// Tüm repository'lerin temel aldığı generic repository interface'i.
/// Business logic içermez; sadece veri erişim operasyonlarını tanımlar.
/// </summary>
/// <typeparam name="T">Domain entity tipi.</typeparam>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IEnumerable<T>> FindAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    void Update(T entity);

    void Remove(T entity);

    Task<bool> ExistsAsync(
        Expression<Func<T, bool>> predicate,
        CancellationToken cancellationToken = default);
}
