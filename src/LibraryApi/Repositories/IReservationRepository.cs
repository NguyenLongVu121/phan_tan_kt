using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Kết quả cập nhật trạng thái yêu cầu đặt mượn sách.
/// </summary>
public sealed record ReservationStatusUpdateResult(
    bool Found,
    bool Success,
    string? ErrorMessage,
    Reservation? Reservation
);

/// <summary>
/// Giao diện lưu trữ và cập nhật yêu cầu đặt mượn sách.
/// </summary>
public interface IReservationRepository
{
    Task<Reservation> CreateAsync(Reservation reservation, CancellationToken cancellationToken = default);
    Task<ReservationStatusUpdateResult> UpdateStatusAsync(Guid id, ReservationStatus newStatus, CancellationToken cancellationToken = default);
}
