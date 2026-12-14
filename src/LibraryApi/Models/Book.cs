namespace LibraryApi.Models;

/// <summary>
/// Đại diện cho thông tin cơ bản và chi tiết của một đầu sách trong thư viện.
/// </summary>
public sealed record Book(
    int Id,
    string Title,
    string Author,
    string Isbn,
    int PublishedYear,
    string Category,
    string Description
);
