using RabbitMQ.Client;

namespace DocVault.Core.Infrastructure.Messaging;

// Publisher und Worker muessen eine Queue mit identischen Einstellungen deklarieren,
// sonst lehnt RabbitMQ sie ab - deshalb steht das nur hier.
internal static class QueueTopology
{
    public static string DeadLetterQueue(string queueName) => $"{queueName}.dead";

    public static async Task DeclareAsync(IChannel channel, string queueName, CancellationToken ct)
    {
        await channel.QueueDeclareAsync(DeadLetterQueue(queueName), durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);

        // Abgelehnte Nachrichten gehen ueber die Default-Exchange in die Dead-Letter-Queue statt verloren.
        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = DeadLetterQueue(queueName)
            },
            cancellationToken: ct);
    }
}
