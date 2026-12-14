namespace LibraryApi.Models;

/// <summary>
/// Đại diện cho thông tin cơ bản, chi tiết và số bản của một đầu sách trong thư viện.
/// </summary>
public sealed record Book(
    int Id,
    string Title,
    string Author,
    string Isbn,
    int PublishedYear,
    string Category,
    string Description,
    int TotalCopies,
    int AvailableCopies
);

/// <summary>
/// Thông tin số bản đang khả dụng của một đầu sách.
/// </summary>
public sealed record BookAvailability(
    int BookId,
    string Title,
    int TotalCopies,
    int AvailableCopies,
    bool IsAvailable
);
