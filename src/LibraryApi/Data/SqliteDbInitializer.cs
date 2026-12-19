using Microsoft.Data.Sqlite;

namespace LibraryApi.Data;

/// <summary>
/// Khởi tạo schema SQLite và dữ liệu sách mẫu khi ứng dụng khởi động.
/// </summary>
public static class SqliteDbInitializer
{
    public static async Task InitializeAsync(string connectionString, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using (var pragmaCmd = connection.CreateCommand())
        {
            pragmaCmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA busy_timeout=5000;";
            await pragmaCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var schemaCmd = connection.CreateCommand())
        {
            schemaCmd.CommandText = """
                CREATE TABLE IF NOT EXISTS Books (
                    Id INTEGER PRIMARY KEY,
                    Title TEXT NOT NULL,
                    Author TEXT NOT NULL,
                    Isbn TEXT NOT NULL,
                    PublishedYear INTEGER NOT NULL,
                    Category TEXT NOT NULL,
                    Description TEXT NOT NULL,
                    TotalCopies INTEGER NOT NULL,
                    AvailableCopies INTEGER NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Reservations (
                    Id TEXT PRIMARY KEY,
                    UserId INTEGER NOT NULL,
                    BookId INTEGER NOT NULL,
                    Status TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL
                );
                """;
            await schemaCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var countCmd = connection.CreateCommand();
        countCmd.CommandText = "SELECT COUNT(1) FROM Books;";
        var count = Convert.ToInt32(await countCmd.ExecuteScalarAsync(cancellationToken));
        if (count > 0)
        {
            return;
        }

        await using var seedCmd = connection.CreateCommand();
        seedCmd.CommandText = """
            INSERT INTO Books (Id, Title, Author, Isbn, PublishedYear, Category, Description, TotalCopies, AvailableCopies)
            VALUES
                (1, 'Designing Data-Intensive Applications', 'Martin Kleppmann', '978-1449373320', 2017, 'Distributed Systems', 'Kiến thức nền tảng về hệ thống phân tán, nhất quán dữ liệu, nhân bản và xử lý bất đồng bộ.', 5, 3),
                (2, 'Clean Architecture', 'Robert C. Martin', '978-0134494166', 2017, 'Software Engineering', 'Hướng dẫn thiết kế kiến trúc phần mềm tách biệt tầng nghiệp vụ và hạ tầng.', 4, 2),
                (3, 'Building Microservices', 'Sam Newman', '978-1492034025', 2021, 'Microservices', 'Thiết kế, triển khai và vận hành các hệ thống microservices phân tán.', 3, 1),
                (4, 'C# 12 in a Nutshell', 'Joseph Albahari', '978-1098147440', 2023, 'Programming', 'Tài liệu tham khảo toàn diện về ngôn ngữ C# và nền tảng .NET.', 6, 4),
                (5, 'Enterprise Integration Patterns', 'Gregor Hohpe, Bobby Woolf', '978-0321200686', 2003, 'Messaging', 'Các mẫu thiết kế giao tiếp bất đồng bộ qua hàng đợi thông điệp (message broker).', 2, 0);
            """;
        await seedCmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
