using LibraryApi.Models;
using Microsoft.Data.Sqlite;

namespace LibraryApi.Repositories;

/// <summary>
/// Lưu trữ và cập nhật trạng thái yêu cầu đặt mượn sách trong cơ sở dữ liệu SQLite dùng chung với ReservationWorker.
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

    public async Task<ReservationStatusUpdateResult> UpdateStatusAsync(
        Guid id,
        ReservationStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using (var pragmaCmd = connection.CreateCommand())
        {
            pragmaCmd.CommandText = "PRAGMA busy_timeout=5000;";
            await pragmaCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        Reservation? current = null;
        await using (var getCmd = connection.CreateCommand())
        {
            getCmd.Transaction = transaction;
            getCmd.CommandText = """
                SELECT Id, UserId, BookId, Status, CreatedAt
                FROM Reservations
                WHERE Id = @Id;
                """;
            getCmd.Parameters.AddWithValue("@Id", id.ToString());

            await using var reader = await getCmd.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                current = new Reservation(
                    Id: Guid.Parse(reader.GetString(0)),
                    UserId: reader.GetInt32(1),
                    BookId: reader.GetInt32(2),
                    Status: Enum.Parse<ReservationStatus>(reader.GetString(3)),
                    CreatedAt: DateTimeOffset.Parse(reader.GetString(4)));
            }
        }

        if (current is null)
        {
            return new ReservationStatusUpdateResult(false, false, $"Không tìm thấy yêu cầu đặt mượn {id}.", null);
        }

        if (current.Status == newStatus)
        {
            await transaction.CommitAsync(cancellationToken);
            return new ReservationStatusUpdateResult(true, true, null, current);
        }

        if (!IsValidTransition(current.Status, newStatus))
        {
            return new ReservationStatusUpdateResult(
                true,
                false,
                $"Không thể chuyển trạng thái từ {current.Status} sang {newStatus}.",
                current);
        }

        if (current.Status == ReservationStatus.Pending && newStatus == ReservationStatus.Reserved)
        {
            await using var checkBookCmd = connection.CreateCommand();
            checkBookCmd.Transaction = transaction;
            checkBookCmd.CommandText = """
                UPDATE Books
                SET AvailableCopies = AvailableCopies - 1
                WHERE Id = @BookId AND AvailableCopies > 0;
                """;
            checkBookCmd.Parameters.AddWithValue("@BookId", current.BookId);
            var affected = await checkBookCmd.ExecuteNonQueryAsync(cancellationToken);
            if (affected == 0)
            {
                return new ReservationStatusUpdateResult(
                    true,
                    false,
                    $"Sách {current.BookId} đã hết bản khả dụng để chuyển sang trạng thái Reserved.",
                    current);
            }
        }
        else if (current.Status == ReservationStatus.Borrowed && newStatus == ReservationStatus.Returned)
        {
            await using var returnBookCmd = connection.CreateCommand();
            returnBookCmd.Transaction = transaction;
            returnBookCmd.CommandText = """
                UPDATE Books
                SET AvailableCopies = MIN(TotalCopies, AvailableCopies + 1)
                WHERE Id = @BookId;
                """;
            returnBookCmd.Parameters.AddWithValue("@BookId", current.BookId);
            await returnBookCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var updateCmd = connection.CreateCommand())
        {
            updateCmd.Transaction = transaction;
            updateCmd.CommandText = "UPDATE Reservations SET Status = @Status WHERE Id = @Id;";
            updateCmd.Parameters.AddWithValue("@Status", newStatus.ToString());
            updateCmd.Parameters.AddWithValue("@Id", id.ToString());
            await updateCmd.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        var updated = current with { Status = newStatus };
        return new ReservationStatusUpdateResult(true, true, null, updated);
    }

    private static bool IsValidTransition(ReservationStatus current, ReservationStatus next) => (current, next) switch
    {
        (ReservationStatus.Pending, ReservationStatus.Reserved) => true,
        (ReservationStatus.Pending, ReservationStatus.Rejected) => true,
        (ReservationStatus.Reserved, ReservationStatus.Borrowed) => true,
        (ReservationStatus.Borrowed, ReservationStatus.Returned) => true,
        _ => false
    };
}
