namespace DocVault.Core.Infrastructure.Messaging;

// Nur der Name der zweiten Queue - Host/Port/Zugangsdaten kommen weiterhin aus
// RabbitMqOptions (gleicher Broker, zwei Queues).
public class GenAiQueueOptions
{
    public const string SectionName = "GenAiQueue";

    public string QueueName { get; set; } = "genai-queue";
}
