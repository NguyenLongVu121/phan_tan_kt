using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Giao diện truy xuất dữ liệu sách cho chức năng tra cứu danh sách và chi tiết sách.
/// </summary>
public interface IBookRepository
{
    Task<IReadOnlyList<Book>> GetAllAsync(string? search = null, CancellationToken cancellationToken = default);
    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
