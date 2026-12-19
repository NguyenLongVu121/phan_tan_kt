using Microsoft.Data.Sqlite;
using ReservationWorker.Messaging;

namespace ReservationWorker.Processing;

/// <summary>
/// Xử lý nghiệp vụ kiểm tra số bản khả dụng và xác nhận (Reserved) hoặc từ chối (Rejected) yêu cầu đặt mượn.
/// </summary>
public sealed class ReservationProcessor(
    IConfiguration configuration,
    ILogger<ReservationProcessor> logger)
{
    private readonly string _connectionString = configuration.GetConnectionString("LibraryDb")
        ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:LibraryDb.");

    public async Task EnsureDatabaseReadyAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode=WAL;
            PRAGMA busy_timeout=5000;

            CREATE TABLE IF NOT EXISTS Books (
                Id INTEGER PRIMARY KEY,
                Title TEXT NOT NULL,
                Author TEXT NOT NULL,
                Isbn TEXT NOT NULL,
                PublishedYear INTEGER NOT NULL,
                Category TEXT NOT NULL,
                Description TEXT NOT NULL,
                TotalCopies INTEGER NOT NULL,
                AvailableCopies INTEGER NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Reservations (
                Id TEXT PRIMARY KEY,
                UserId INTEGER NOT NULL,
                BookId INTEGER NOT NULL,
                Status TEXT NOT NULL,
                CreatedAt TEXT NOT NULL
            );
            """;
        await cmd.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<string> ProcessAsync(
        ReservationRequestedMessage message,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var pragmaCmd = connection.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA busy_timeout=5000;";
        await pragmaCmd.ExecuteNonQueryAsync(cancellationToken);

        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        int? availableCopies = null;
        await using (var checkCmd = connection.CreateCommand())
        {
            checkCmd.Transaction = transaction;
            checkCmd.CommandText = "SELECT AvailableCopies FROM Books WHERE Id = @BookId;";
            checkCmd.Parameters.AddWithValue("@BookId", message.BookId);

            var scalar = await checkCmd.ExecuteScalarAsync(cancellationToken);
            if (scalar is not null && scalar != DBNull.Value)
            {
                availableCopies = Convert.ToInt32(scalar);
            }
        }

        string newStatus;
        if (availableCopies is > 0)
        {
            await using (var decCmd = connection.CreateCommand())
            {
                decCmd.Transaction = transaction;
                decCmd.CommandText = """
                    UPDATE Books
                    SET AvailableCopies = AvailableCopies - 1
                    WHERE Id = @BookId AND AvailableCopies > 0;
                    """;
                decCmd.Parameters.AddWithValue("@BookId", message.BookId);
                await decCmd.ExecuteNonQueryAsync(cancellationToken);
            }

            newStatus = "Reserved";
            await UpdateReservationStatusAsync(connection, transaction, message.ReservationId, newStatus, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Xác nhận yêu cầu đặt mượn {ReservationId} -> {Status} (UserId={UserId}, BookId={BookId}, còn {Remaining} bản khả dụng).",
                message.ReservationId,
                newStatus,
                message.UserId,
                message.BookId,
                availableCopies.Value - 1);
        }
        else
        {
            newStatus = "Rejected";
            await UpdateReservationStatusAsync(connection, transaction, message.ReservationId, newStatus, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogWarning(
                "Từ chối yêu cầu đặt mượn {ReservationId} -> {Status} (UserId={UserId}, BookId={BookId}, không còn bản khả dụng).",
                message.ReservationId,
                newStatus,
                message.UserId,
                message.BookId);
        }

        return newStatus;
    }

    private static async Task UpdateReservationStatusAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        Guid reservationId,
        string status,
        CancellationToken cancellationToken)
    {
        await using var updateCmd = connection.CreateCommand();
        updateCmd.Transaction = transaction;
        updateCmd.CommandText = "UPDATE Reservations SET Status = @Status WHERE Id = @Id;";
        updateCmd.Parameters.AddWithValue("@Status", status);
        updateCmd.Parameters.AddWithValue("@Id", reservationId.ToString());
        await updateCmd.ExecuteNonQueryAsync(cancellationToken);
    }
}
