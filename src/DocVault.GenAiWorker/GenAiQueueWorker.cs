using DocVault.Core.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace DocVault.GenAiWorker;

// Abonniert die genai-queue und gibt jede Nachricht an den IGenAiMessageHandler weiter.
// Gleiches Muster wie OcrQueueWorker - Ack erst nach erfolgreicher Verarbeitung.
public sealed class GenAiQueueWorker : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly RabbitMqOptions _connectionOptions;
    private readonly GenAiQueueOptions _queueOptions;
    private readonly IGenAiMessageHandler _handler;
    private readonly ILogger<GenAiQueueWorker> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public GenAiQueueWorker(
        IOptions<RabbitMqOptions> connectionOptions,
        IOptions<GenAiQueueOptions> queueOptions,
        IGenAiMessageHandler handler,
        ILogger<GenAiQueueWorker> logger)
    {
        _connectionOptions = connectionOptions.Value;
        _queueOptions = queueOptions.Value;
        _handler = handler;
        _logger = logger;
    }


    //Das ist die Stelle, wo sich der GenAI-Worker bei RabbitMQ anmeldet für die Queue genai-queue
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _connection = await ConnectAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.QueueDeclareAsync(
            queue: _queueOptions.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: stoppingToken);

        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnMessageReceivedAsync;
        await _channel.BasicConsumeAsync(_queueOptions.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        _logger.LogInformation("GenAI worker is listening on queue {Queue}", _queueOptions.QueueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // normales Herunterfahren
        }
    }

    // Nimmt eine Nachricht entgegen, verarbeitet sie, meldet RabbitMQ das Ergebnis zurück
    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs args)
    {
        bool processed;
        try
        {
            processed = await _handler.HandleAsync(args.Body, args.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processing message {DeliveryTag} failed", args.DeliveryTag);
            processed = false;
        }

        if (processed)
            await _channel!.BasicAckAsync(args.DeliveryTag, multiple: false);
        else
            await _channel!.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false);
    }


    //Falls RabbitMQ beim Start noch nicht bereit ist: 5 Sekunden warten, nochmal probieren, wiederholen bis es klappt.
    private async Task<IConnection> ConnectAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = _connectionOptions.Host,
            Port = _connectionOptions.Port,
            UserName = _connectionOptions.UserName,
            Password = _connectionOptions.Password
        };

        while (true)
        {
            try
            {
                var connection = await factory.CreateConnectionAsync(ct);
                _logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}", _connectionOptions.Host, _connectionOptions.Port);
                return connection;
            }
            catch (BrokerUnreachableException)
            {
                _logger.LogWarning("RabbitMQ at {Host}:{Port} is not reachable, retrying in {Delay} s",
                    _connectionOptions.Host, _connectionOptions.Port, RetryDelay.TotalSeconds);
                await Task.Delay(RetryDelay, ct);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        if (_channel is not null)
            await _channel.DisposeAsync();
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}
