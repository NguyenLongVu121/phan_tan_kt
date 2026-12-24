using System.Collections.Concurrent;
using LibraryApi.Models;

namespace LibraryApi.Repositories;

/// <summary>
/// Kho lưu trữ yêu cầu đặt mượn sách tạm thời trong bộ nhớ.
/// </summary>
public sealed class InMemoryReservationRepository : IReservationRepository
{
    private readonly ConcurrentDictionary<Guid, Reservation> _reservations = new();

    public Task<Reservation> CreateAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _reservations[reservation.Id] = reservation;
        return Task.FromResult(reservation);
    }

    public Task<ReservationStatusUpdateResult> UpdateStatusAsync(
        Guid id,
        ReservationStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_reservations.TryGetValue(id, out var current))
        {
            return Task.FromResult(new ReservationStatusUpdateResult(false, false, $"Không tìm thấy yêu cầu đặt mượn {id}.", null));
        }

        var updated = current with { Status = newStatus };
        _reservations[id] = updated;
        return Task.FromResult(new ReservationStatusUpdateResult(true, true, null, updated));
    }
}
