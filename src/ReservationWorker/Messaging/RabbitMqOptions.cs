namespace ReservationWorker.Messaging;

/// <summary>
/// Cấu hình kết nối RabbitMQ cho ReservationWorker (tách khỏi mã nguồn).
/// </summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string HostName { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string QueueName { get; set; } = "reservation-requests";
}
