using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ReservationWorker.Messaging;
using ReservationWorker.Processing;

namespace ReservationWorker;

/// <summary>
/// BackgroundService lắng nghe hàng đợi RabbitMQ và xử lý bất đồng bộ yêu cầu đặt mượn sách.
/// </summary>
public sealed class ReservationWorkerService(
    IOptions<RabbitMqOptions> options,
    ReservationProcessor processor,
    ILogger<ReservationWorkerService> logger) : BackgroundService
{
    private readonly RabbitMqOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await processor.EnsureDatabaseReadyAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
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

                await using var connection = await factory.CreateConnectionAsync(stoppingToken);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

                await channel.QueueDeclareAsync(
                    queue: _options.QueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null,
                    cancellationToken: stoppingToken);

                await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    try
                    {
                        var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                        var message = JsonSerializer.Deserialize<ReservationRequestedMessage>(json);

                        if (message is null)
                        {
                            logger.LogWarning("Nhận thông điệp rỗng hoặc không hợp lệ, bỏ qua.");
                            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                            return;
                        }

                        logger.LogInformation(
                            "Worker nhận yêu cầu đặt mượn {ReservationId} (BookId={BookId}, UserId={UserId}) từ queue '{QueueName}'.",
                            message.ReservationId,
                            message.BookId,
                            message.UserId,
                            _options.QueueName);

                        await processor.ProcessAsync(message, stoppingToken);
                        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Lỗi khi xử lý thông điệp từ RabbitMQ, đưa lại vào queue.");
                        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                    }
                };

                await channel.BasicConsumeAsync(
                    queue: _options.QueueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: stoppingToken);

                logger.LogInformation(
                    "ReservationWorker đang lắng nghe queue '{QueueName}' tại {HostName}:{Port}.",
                    _options.QueueName,
                    _options.HostName,
                    _options.Port);

                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Không thể kết nối RabbitMQ ({HostName}:{Port}). Thử kết nối lại sau 5 giây...",
                    _options.HostName,
                    _options.Port);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
