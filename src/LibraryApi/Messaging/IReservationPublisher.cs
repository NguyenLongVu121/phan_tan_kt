namespace LibraryApi.Messaging;

/// <summary>
/// Giao diện gửi thông điệp yêu cầu đặt mượn sách vào message broker.
/// </summary>
public interface IReservationPublisher
{
    Task<bool> PublishAsync(ReservationRequestedMessage message, CancellationToken cancellationToken = default);
}
