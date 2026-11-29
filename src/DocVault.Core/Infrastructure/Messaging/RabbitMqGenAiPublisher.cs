using System.Text.Json;
using DocVault.Core.Exceptions;
using DocVault.Core.ServiceAgents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace DocVault.Core.Infrastructure.Messaging;

// Gleiches Muster wie RabbitMqDocumentPublisher, nur fuer die zweite Queue (genai-queue).
public sealed class RabbitMqGenAiPublisher : IGenAiQueuePublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _connectionOptions;
    private readonly GenAiQueueOptions _queueOptions;
    private readonly ILogger<RabbitMqGenAiPublisher> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    public RabbitMqGenAiPublisher(
        IOptions<RabbitMqOptions> connectionOptions,
        IOptions<GenAiQueueOptions> queueOptions,
        ILogger<RabbitMqGenAiPublisher> logger)
    {
        _connectionOptions = connectionOptions.Value;
        _queueOptions = queueOptions.Value;
        _logger = logger;
    }

    public async Task PublishSummaryRequestedAsync(GenAiSummaryRequestedMessage message, CancellationToken ct = default)
    {
        try
        {
            await PublishAsync(message, ct);
        }
        catch (Exception ex) when (ex is RabbitMQClientException or IOException or TimeoutException)
        {
            _logger.LogError(ex, "Could not publish document {DocumentId} to queue {Queue}",
                message.DocumentId, _queueOptions.QueueName);
            throw new MessagingException("The message broker is not reachable.", ex);
        }
    }

    private async Task PublishAsync(GenAiSummaryRequestedMessage message, CancellationToken ct)
    {
        var connection = await GetConnectionAsync(ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        await channel.QueueDeclareAsync(
            queue: _queueOptions.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: ct);

        var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json"
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: _queueOptions.QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: ct);

        _logger.LogInformation("Published document {DocumentId} to queue {Queue}",
            message.DocumentId, _queueOptions.QueueName);
    }

    private async Task<IConnection> GetConnectionAsync(CancellationToken ct)
    {
        if (_connection is { IsOpen: true })
            return _connection;

        await _connectionLock.WaitAsync(ct);
        try
        {
            if (_connection is { IsOpen: true })
                return _connection;

            var factory = new ConnectionFactory
            {
                HostName = _connectionOptions.Host,
                Port = _connectionOptions.Port,
                UserName = _connectionOptions.UserName,
                Password = _connectionOptions.Password
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}", _connectionOptions.Host, _connectionOptions.Port);
            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();

        _connectionLock.Dispose();
    }
}
