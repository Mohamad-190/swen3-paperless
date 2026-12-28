using System.Text.Json;
using DocVault.Core.Exceptions;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace DocVault.Core.Infrastructure.Messaging;

// Gemeinsame Basis der Publisher. Singleton: eine Verbindung fuer die ganze App, pro Nachricht
// ein eigener Channel (Channels sind nicht thread-safe).
public abstract class RabbitMqPublisher : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RabbitMqOptions _options;
    private readonly string _queueName;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;

    protected RabbitMqPublisher(RabbitMqOptions options, string queueName, ILogger logger)
    {
        _options = options;
        _queueName = queueName;
        _logger = logger;
    }

    protected async Task PublishAsync<T>(T message, Guid documentId, CancellationToken ct)
    {
        try
        {
            var connection = await GetConnectionAsync(ct);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
            await QueueTopology.DeclareAsync(channel, _queueName, ct);

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _queueName,
                mandatory: false,
                basicProperties: new BasicProperties { Persistent = true, ContentType = "application/json" },
                body: JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions),
                cancellationToken: ct);

            _logger.LogInformation("Published document {DocumentId} to queue {Queue}", documentId, _queueName);
        }
        catch (Exception ex) when (ex is RabbitMQClientException or IOException or TimeoutException)
        {
            _logger.LogError(ex, "Could not publish document {DocumentId} to queue {Queue}", documentId, _queueName);
            throw new MessagingException("The message broker is not reachable.", ex);
        }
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
                HostName = _options.Host,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password
            };

            _connection = await factory.CreateConnectionAsync(ct);
            _logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}", _options.Host, _options.Port);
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
