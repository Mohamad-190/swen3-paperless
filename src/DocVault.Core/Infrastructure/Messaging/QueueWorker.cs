using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Retry;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace DocVault.Core.Infrastructure.Messaging;

// Gemeinsame Basis der Worker: abonniert eine Queue und bestaetigt (Ack) jede Nachricht erst nach
// der Verarbeitung, damit bei einem Absturz keine verloren geht.
public abstract class QueueWorker : BackgroundService
{
    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    private readonly RabbitMqOptions _options;
    private readonly string _queueName;
    private readonly ILogger _logger;
    private readonly ResiliencePipeline _retry;
    private IConnection? _connection;
    private IChannel? _channel;

    protected QueueWorker(RabbitMqOptions options, string queueName, ILogger logger)
    {
        _options = options;
        _queueName = queueName;
        _logger = logger;

        // Voruebergehende Stoerungen (z. B. Datenbank kurz weg) mit steigender Wartezeit ueberbruecken.
        _retry = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = options.RetryDelay,
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    _logger.LogWarning(args.Outcome.Exception, "Processing a message from {Queue} failed, retry {Attempt} in {Delay} s",
                        _queueName, args.AttemptNumber + 1, args.RetryDelay.TotalSeconds);
                    return default;
                }
            })
            .Build();
    }

    // true = verarbeitet (Ack), false = nicht verarbeitbar (sofort Dead-Letter-Queue),
    // Exception = voruebergehender Fehler (Retry, danach Dead-Letter-Queue)
    protected abstract Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _connection = await ConnectAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await QueueTopology.DeclareAsync(_channel, _queueName, stoppingToken);

        // Immer nur eine unbestaetigte Nachricht pro Worker -> faire Verteilung bei mehreren Workern.
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnMessageReceivedAsync;
        await _channel.BasicConsumeAsync(_queueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        _logger.LogInformation("Worker is listening on queue {Queue}", _queueName);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // normales Herunterfahren
        }
    }

    private async Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs args)
    {
        if (await ProcessAsync(args.Body, args.CancellationToken))
        {
            await _channel!.BasicAckAsync(args.DeliveryTag, multiple: false);
        }
        else
        {
            _logger.LogError("Message {DeliveryTag} from {Queue} moved to the dead letter queue", args.DeliveryTag, _queueName);
            await _channel!.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: false);
        }
    }

    public async Task<bool> ProcessAsync(ReadOnlyMemory<byte> body, CancellationToken ct = default)
    {
        try
        {
            return await _retry.ExecuteAsync(async token => await HandleAsync(body, token), ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Processing a message from {Queue} failed after all retries", _queueName);
            return false;
        }
    }

    // RabbitMQ ist beim Start evtl. noch nicht bereit -> so lange erneut versuchen, bis es klappt.
    private async Task<IConnection> ConnectAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.Host,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        while (true)
        {
            try
            {
                var connection = await factory.CreateConnectionAsync(ct);
                _logger.LogInformation("Connected to RabbitMQ at {Host}:{Port}", _options.Host, _options.Port);
                return connection;
            }
            catch (BrokerUnreachableException)
            {
                _logger.LogWarning("RabbitMQ at {Host}:{Port} is not reachable, retrying in {Delay} s",
                    _options.Host, _options.Port, ReconnectDelay.TotalSeconds);
                await Task.Delay(ReconnectDelay, ct);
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
