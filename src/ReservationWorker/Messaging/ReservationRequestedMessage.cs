namespace ReservationWorker.Messaging;

/// <summary>
/// Thông điệp yêu cầu đặt mượn sách nhận từ RabbitMQ.
/// </summary>
public sealed record ReservationRequestedMessage(
    Guid ReservationId,
    int UserId,
    int BookId,
    DateTimeOffset RequestedAt
);
