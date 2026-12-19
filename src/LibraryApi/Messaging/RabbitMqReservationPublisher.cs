using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace LibraryApi.Messaging;

/// <summary>
/// Gửi thông điệp yêu cầu đặt mượn sách vào hàng đợi RabbitMQ.
/// </summary>
public sealed class RabbitMqReservationPublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqReservationPublisher> logger) : IReservationPublisher
{
    private readonly RabbitMqOptions _options = options.Value;

    public async Task<bool> PublishAsync(
        ReservationRequestedMessage message,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password
            };

            await using var connection = await factory.CreateConnectionAsync(cancellationToken);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                queue: _options.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            var payload = JsonSerializer.Serialize(message);
            var body = Encoding.UTF8.GetBytes(payload);

            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = message.ReservationId.ToString()
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _options.QueueName,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            logger.LogInformation(
                "Đã đưa yêu cầu đặt mượn {ReservationId} vào RabbitMQ queue '{QueueName}' ({HostName}:{Port}).",
                message.ReservationId,
                _options.QueueName,
                _options.HostName,
                _options.Port);

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Không thể kết nối RabbitMQ ({HostName}:{Port}) để đẩy yêu cầu {ReservationId} vào queue '{QueueName}'. Yêu cầu vẫn được lưu ở trạng thái Pending.",
                _options.HostName,
                _options.Port,
                message.ReservationId,
                _options.QueueName);

            return false;
        }
    }
}
