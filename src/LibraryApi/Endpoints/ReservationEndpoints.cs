using LibraryApi.Models;
using LibraryApi.Repositories;

namespace LibraryApi.Endpoints;

/// <summary>
/// Định nghĩa Minimal API endpoint cho chức năng 3: Gửi yêu cầu đặt mượn sách.
/// </summary>
public static class ReservationEndpoints
{
    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/reservations");

        group.MapPost("/", async (
            CreateReservationRequest request,
            IBookRepository bookRepository,
            IReservationRepository reservationRepository,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryApi.ReservationEndpoints");
            logger.LogInformation(
                "Nhận yêu cầu đặt mượn sách: UserId = {UserId}, BookId = {BookId}",
                request.UserId,
                request.BookId);

            if (request.UserId <= 0 || request.BookId <= 0)
            {
                logger.LogWarning(
                    "Yêu cầu đặt mượn không hợp lệ: UserId = {UserId}, BookId = {BookId}",
                    request.UserId,
                    request.BookId);
                return Results.BadRequest(new { message = "UserId và BookId phải lớn hơn 0." });
            }

            var book = await bookRepository.GetByIdAsync(request.BookId, cancellationToken);
            if (book is null)
            {
                logger.LogWarning("Không tìm thấy sách có mã {BookId} khi tạo yêu cầu đặt mượn.", request.BookId);
                return Results.NotFound(new { message = $"Không tìm thấy sách có mã {request.BookId}." });
            }

            var reservation = new Reservation(
                Id: Guid.NewGuid(),
                UserId: request.UserId,
                BookId: request.BookId,
                Status: ReservationStatus.Pending,
                CreatedAt: DateTimeOffset.UtcNow
            );

            var created = await reservationRepository.CreateAsync(reservation, cancellationToken);

            logger.LogInformation(
                "Đã tạo yêu cầu đặt mượn Id = {ReservationId} với trạng thái {Status} cho sách {BookId} ({Title}).",
                created.Id,
                created.Status,
                book.Id,
                book.Title);

            return Results.Created($"/reservations/{created.Id}", created);
        });

        return app;
    }
}
