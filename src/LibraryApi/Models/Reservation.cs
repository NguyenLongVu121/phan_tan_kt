namespace LibraryApi.Models;

/// <summary>
/// Các trạng thái xử lý của một yêu cầu đặt mượn sách.
/// </summary>
public enum ReservationStatus
{
    Pending,
    Reserved,
    Rejected,
    Borrowed,
    Returned
}

/// <summary>
/// Dữ liệu đầu vào khi người dùng gửi yêu cầu đặt mượn sách.
/// </summary>
public sealed record CreateReservationRequest(
    int UserId,
    int BookId
);

/// <summary>
/// Dữ liệu đầu vào khi cập nhật trạng thái yêu cầu đặt mượn sách.
/// </summary>
public sealed record UpdateReservationStatusRequest(
    ReservationStatus Status
);

/// <summary>
/// Thông tin yêu cầu đặt mượn sách trong hệ thống.
/// </summary>
public sealed record Reservation(
    Guid Id,
    int UserId,
    int BookId,
    ReservationStatus Status,
    DateTimeOffset CreatedAt
);
