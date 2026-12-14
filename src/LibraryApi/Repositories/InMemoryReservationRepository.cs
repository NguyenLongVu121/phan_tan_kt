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
}
