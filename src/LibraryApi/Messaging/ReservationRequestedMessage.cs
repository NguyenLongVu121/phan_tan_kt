namespace LibraryApi.Messaging;

/// <summary>
/// Thông điệp yêu cầu đặt mượn sách được gửi vào RabbitMQ để Worker xử lý bất đồng bộ.
/// </summary>
public sealed record ReservationRequestedMessage(
    Guid ReservationId,
    int UserId,
    int BookId,
    DateTimeOffset RequestedAt
);
