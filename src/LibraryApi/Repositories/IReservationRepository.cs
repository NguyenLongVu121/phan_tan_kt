using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Giao diện lưu trữ yêu cầu đặt mượn sách.
/// </summary>
public interface IReservationRepository
{
    Task<Reservation> CreateAsync(Reservation reservation, CancellationToken cancellationToken = default);
}
