using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Giao diện truy xuất dữ liệu sách và số bản khả dụng.
/// </summary>
public interface IBookRepository
{
    Task<IReadOnlyList<Book>> GetAllAsync(string? search = null, bool? availableOnly = null, CancellationToken cancellationToken = default);
    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<BookAvailability?> GetAvailabilityByIdAsync(int id, CancellationToken cancellationToken = default);
}
