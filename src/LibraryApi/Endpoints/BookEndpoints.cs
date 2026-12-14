using LibraryApi.Repositories;

namespace LibraryApi.Endpoints;

/// <summary>
/// Định nghĩa các Minimal API endpoint cho chức năng 1: Tra cứu danh sách và chi tiết sách.
/// </summary>
public static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/books");

        group.MapGet("/", async (
            string? search,
            IBookRepository repository,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryApi.BookEndpoints");
            logger.LogInformation("Tra cứu danh sách sách. Từ khóa tìm kiếm: {Search}", search ?? "(không có)");

            var books = await repository.GetAllAsync(search, cancellationToken);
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

        return app;
    }
}
