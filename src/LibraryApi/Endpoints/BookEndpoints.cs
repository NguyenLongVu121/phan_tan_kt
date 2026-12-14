using LibraryApi.Repositories;

namespace LibraryApi.Endpoints;

/// <summary>
/// Định nghĩa các Minimal API endpoint cho chức năng 1 (tra cứu sách) và chức năng 2 (tra cứu số bản đang khả dụng).
/// </summary>
public static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/books");

        group.MapGet("/", async (
            string? search,
            bool? availableOnly,
            IBookRepository repository,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryApi.BookEndpoints");
            logger.LogInformation(
                "Tra cứu danh sách sách. Từ khóa: {Search}, Chỉ lấy sách khả dụng: {AvailableOnly}",
                search ?? "(không có)",
                availableOnly ?? false);

            var books = await repository.GetAllAsync(search, availableOnly, cancellationToken);
            logger.LogInformation("Trả về {Count} đầu sách.", books.Count);

            return Results.Ok(books);
        });

        group.MapGet("/{id:int}", async (
            int id,
            IBookRepository repository,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryApi.BookEndpoints");
            logger.LogInformation("Tra cứu chi tiết sách với Id = {BookId}", id);

            var book = await repository.GetByIdAsync(id, cancellationToken);
            if (book is null)
            {
                logger.LogWarning("Không tìm thấy sách với Id = {BookId}", id);
                return Results.NotFound(new { message = $"Không tìm thấy sách có mã {id}." });
            }

            logger.LogInformation("Đã tìm thấy sách: {Title} (Id = {BookId})", book.Title, id);
            return Results.Ok(book);
        });

        group.MapGet("/{id:int}/availability", async (
            int id,
            IBookRepository repository,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryApi.BookEndpoints");
            logger.LogInformation("Tra cứu số bản đang khả dụng cho sách Id = {BookId}", id);

            var availability = await repository.GetAvailabilityByIdAsync(id, cancellationToken);
            if (availability is null)
            {
                logger.LogWarning("Không tìm thấy sách để kiểm tra số bản với Id = {BookId}", id);
                return Results.NotFound(new { message = $"Không tìm thấy sách có mã {id}." });
            }

            logger.LogInformation(
                "Sách Id = {BookId} ({Title}) còn {AvailableCopies}/{TotalCopies} bản khả dụng.",
                availability.BookId,
                availability.Title,
                availability.AvailableCopies,
                availability.TotalCopies);

            return Results.Ok(availability);
        });

        return app;
    }
}
