using LibraryApi.Models;
using Microsoft.Data.Sqlite;

namespace LibraryApi.Repositories;

/// <summary>
/// Lưu trữ yêu cầu đặt mượn sách vào cơ sở dữ liệu SQLite dùng chung với ReservationWorker.
/// </summary>
public sealed class SqliteReservationRepository(IConfiguration configuration) : IReservationRepository
{
    private readonly string _connectionString = configuration.GetConnectionString("LibraryDb")
        ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:LibraryDb.");

    public async Task<Reservation> CreateAsync(Reservation reservation, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            INSERT INTO Reservations (Id, UserId, BookId, Status, CreatedAt)
            VALUES (@Id, @UserId, @BookId, @Status, @CreatedAt);
            """;
        cmd.Parameters.AddWithValue("@Id", reservation.Id.ToString());
        cmd.Parameters.AddWithValue("@UserId", reservation.UserId);
        cmd.Parameters.AddWithValue("@BookId", reservation.BookId);
        cmd.Parameters.AddWithValue("@Status", reservation.Status.ToString());
        cmd.Parameters.AddWithValue("@CreatedAt", reservation.CreatedAt.ToString("O"));

        await cmd.ExecuteNonQueryAsync(cancellationToken);
        return reservation;
    }
}
