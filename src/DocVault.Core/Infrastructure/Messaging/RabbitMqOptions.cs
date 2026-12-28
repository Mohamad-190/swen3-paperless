namespace DocVault.Core.Infrastructure.Messaging;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMQ";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string UserName { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    public string QueueName { get; set; } = "ocr-queue";

    // Wartezeit vor dem ersten Retry eines Workers, verdoppelt sich danach.
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);
}
