using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Kho dữ liệu sách tạm thời trong bộ nhớ (seed sẵn dữ liệu mẫu để phục vụ tra cứu).
/// </summary>
public sealed class InMemoryBookRepository : IBookRepository
{
    private static readonly IReadOnlyList<Book> SeedBooks =
    [
        new Book(
            Id: 1,
            Title: "Designing Data-Intensive Applications",
            Author: "Martin Kleppmann",
            Isbn: "978-1449373320",
            PublishedYear: 2017,
            Category: "Distributed Systems",
            Description: "Kiến thức nền tảng về hệ thống phân tán, nhất quán dữ liệu, nhân bản và xử lý bất đồng bộ."
        ),
        new Book(
            Id: 2,
            Title: "Clean Architecture",
            Author: "Robert C. Martin",
            Isbn: "978-0134494166",
            PublishedYear: 2017,
            Category: "Software Engineering",
            Description: "Hướng dẫn thiết kế kiến trúc phần mềm tách biệt tầng nghiệp vụ và hạ tầng."
        ),
        new Book(
            Id: 3,
            Title: "Building Microservices",
            Author: "Sam Newman",
            Isbn: "978-1492034025",
            PublishedYear: 2021,
            Category: "Microservices",
            Description: "Thiết kế, triển khai và vận hành các hệ thống microservices phân tán."
        ),
        new Book(
            Id: 4,
            Title: "C# 12 in a Nutshell",
            Author: "Joseph Albahari",
            Isbn: "978-1098147440",
            PublishedYear: 2023,
            Category: "Programming",
            Description: "Tài liệu tham khảo toàn diện về ngôn ngữ C# và nền tảng .NET."
        ),
        new Book(
            Id: 5,
            Title: "Enterprise Integration Patterns",
            Author: "Gregor Hohpe, Bobby Woolf",
            Isbn: "978-0321200686",
            PublishedYear: 2003,
            Category: "Messaging",
            Description: "Các mẫu thiết kế giao tiếp bất đồng bộ qua hàng đợi thông điệp (message broker)."
        )
    ];

    public Task<IReadOnlyList<Book>> GetAllAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(search))
        {
            return Task.FromResult(SeedBooks);
        }

        var keyword = search.Trim();
        IReadOnlyList<Book> filtered = SeedBooks
            .Where(b =>
                b.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                b.Author.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                b.Isbn.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return Task.FromResult(filtered);
    }

    public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var book = SeedBooks.FirstOrDefault(b => b.Id == id);
        return Task.FromResult(book);
    }
}
