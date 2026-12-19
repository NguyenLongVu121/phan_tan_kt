using LibraryApi.Models;
using Microsoft.Data.Sqlite;

namespace LibraryApi.Repositories;

/// <summary>
/// Truy xuất dữ liệu sách và số bản khả dụng từ cơ sở dữ liệu SQLite dùng chung.
/// </summary>
public sealed class SqliteBookRepository(IConfiguration configuration) : IBookRepository
{
    private readonly string _connectionString = configuration.GetConnectionString("LibraryDb")
        ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:LibraryDb.");

    public async Task<IReadOnlyList<Book>> GetAllAsync(
        string? search = null,
        bool? availableOnly = null,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var conditions = new List<string>();
        await using var cmd = connection.CreateCommand();

        if (!string.IsNullOrWhiteSpace(search))
        {
            conditions.Add("(Title LIKE @Keyword OR Author LIKE @Keyword OR Isbn LIKE @Keyword)");
            cmd.Parameters.AddWithValue("@Keyword", $"%{search.Trim()}%");
        }

        if (availableOnly == true)
        {
            conditions.Add("AvailableCopies > 0");
        }

        var whereClause = conditions.Count > 0 ? "WHERE " + string.Join(" AND ", conditions) : string.Empty;
        cmd.CommandText = $"""
            SELECT Id, Title, Author, Isbn, PublishedYear, Category, Description, TotalCopies, AvailableCopies
            FROM Books
            {whereClause}
            ORDER BY Id;
            """;

        var books = new List<Book>();
        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            books.Add(ReadBook(reader));
        }

        return books;
    }

    public async Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            SELECT Id, Title, Author, Isbn, PublishedYear, Category, Description, TotalCopies, AvailableCopies
            FROM Books
            WHERE Id = @Id;
            """;
        cmd.Parameters.AddWithValue("@Id", id);

        await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadBook(reader) : null;
    }

    public async Task<BookAvailability?> GetAvailabilityByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await GetByIdAsync(id, cancellationToken);
        if (book is null)
        {
            return null;
        }

        return new BookAvailability(
            BookId: book.Id,
            Title: book.Title,
            TotalCopies: book.TotalCopies,
            AvailableCopies: book.AvailableCopies,
            IsAvailable: book.AvailableCopies > 0);
    }

    private static Book ReadBook(SqliteDataReader reader) => new(
        Id: reader.GetInt32(0),
        Title: reader.GetString(1),
        Author: reader.GetString(2),
        Isbn: reader.GetString(3),
        PublishedYear: reader.GetInt32(4),
        Category: reader.GetString(5),
        Description: reader.GetString(6),
        TotalCopies: reader.GetInt32(7),
        AvailableCopies: reader.GetInt32(8));
}
