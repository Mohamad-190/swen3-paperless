namespace DocVault.Core.Infrastructure.Messaging;

// Nur die Namen der GenAI-Queues - Host/Port/Zugangsdaten kommen weiterhin aus
// RabbitMqOptions (gleicher Broker).
public class GenAiQueueOptions
{
    public const string SectionName = "GenAiQueue";

    public string QueueName { get; set; } = "genai-queue";

    // Rueckweg: fertige Zusammenfassungen vom GenAiWorker zur WebApi
    public string SummaryQueueName { get; set; } = "summary-queue";
}
