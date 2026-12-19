using LibraryApi.Messaging;
using LibraryApi.Models;
using LibraryApi.Repositories;

namespace LibraryApi.Endpoints;

/// <summary>
/// Định nghĩa Minimal API endpoint cho chức năng 3 (gửi yêu cầu đặt mượn) và chức năng 4 (đưa yêu cầu vào RabbitMQ).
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
            IReservationPublisher reservationPublisher,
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

            var queued = await reservationPublisher.PublishAsync(
                new ReservationRequestedMessage(
                    ReservationId: created.Id,
                    UserId: created.UserId,
                    BookId: created.BookId,
                    RequestedAt: created.CreatedAt),
                cancellationToken);

            logger.LogInformation(
                "Đã tạo yêu cầu đặt mượn Id = {ReservationId} (Status = {Status}, Queued = {Queued}) cho sách {BookId} ({Title}).",
                created.Id,
                created.Status,
                queued,
                book.Id,
                book.Title);

            return Results.Created($"/reservations/{created.Id}", new
            {
                created.Id,
                created.UserId,
                created.BookId,
                created.Status,
                created.CreatedAt,
                Queued = queued
            });
        });

        return app;
    }
}
