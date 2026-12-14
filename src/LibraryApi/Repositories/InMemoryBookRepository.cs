using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Kho dữ liệu sách tạm thời trong bộ nhớ (seed sẵn dữ liệu mẫu kèm số bản khả dụng).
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
            Description: "Kiến thức nền tảng về hệ thống phân tán, nhất quán dữ liệu, nhân bản và xử lý bất đồng bộ.",
            TotalCopies: 5,
            AvailableCopies: 3
        ),
        new Book(
            Id: 2,
            Title: "Clean Architecture",
            Author: "Robert C. Martin",
            Isbn: "978-0134494166",
            PublishedYear: 2017,
            Category: "Software Engineering",
            Description: "Hướng dẫn thiết kế kiến trúc phần mềm tách biệt tầng nghiệp vụ và hạ tầng.",
            TotalCopies: 4,
            AvailableCopies: 2
        ),
        new Book(
            Id: 3,
            Title: "Building Microservices",
            Author: "Sam Newman",
            Isbn: "978-1492034025",
            PublishedYear: 2021,
            Category: "Microservices",
            Description: "Thiết kế, triển khai và vận hành các hệ thống microservices phân tán.",
            TotalCopies: 3,
            AvailableCopies: 1
        ),
        new Book(
            Id: 4,
            Title: "C# 12 in a Nutshell",
            Author: "Joseph Albahari",
            Isbn: "978-1098147440",
            PublishedYear: 2023,
            Category: "Programming",
            Description: "Tài liệu tham khảo toàn diện về ngôn ngữ C# và nền tảng .NET.",
            TotalCopies: 6,
            AvailableCopies: 4
        ),
        new Book(
            Id: 5,
            Title: "Enterprise Integration Patterns",
            Author: "Gregor Hohpe, Bobby Woolf",
            Isbn: "978-0321200686",
            PublishedYear: 2003,
            Category: "Messaging",
            Description: "Các mẫu thiết kế giao tiếp bất đồng bộ qua hàng đợi thông điệp (message broker).",
            TotalCopies: 2,
            AvailableCopies: 0
        )
    ];

    public Task<IReadOnlyList<Book>> GetAllAsync(
        string? search = null,
        bool? availableOnly = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        IEnumerable<Book> query = SeedBooks;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(b =>
                b.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                b.Author.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                b.Isbn.Contains(keyword, StringComparison.OrdinalIgnoreCase));
        }

        if (availableOnly == true)
        {
            query = query.Where(b => b.AvailableCopies > 0);
        }

        IReadOnlyList<Book> result = query.ToList();
        return Task.FromResult(result);
    }

    public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var book = SeedBooks.FirstOrDefault(b => b.Id == id);
        return Task.FromResult(book);
    }

    public Task<BookAvailability?> GetAvailabilityByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var book = SeedBooks.FirstOrDefault(b => b.Id == id);
        if (book is null)
        {
            return Task.FromResult<BookAvailability?>(null);
        }

        var availability = new BookAvailability(
            BookId: book.Id,
            Title: book.Title,
            TotalCopies: book.TotalCopies,
            AvailableCopies: book.AvailableCopies,
            IsAvailable: book.AvailableCopies > 0
        );

        return Task.FromResult<BookAvailability?>(availability);
    }
}
