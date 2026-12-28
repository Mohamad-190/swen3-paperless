using DocVault.Core.Infrastructure.Messaging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocVault.Tests.Infrastructure;

public class QueueWorkerTests
{
    [Fact]
    public async Task ProcessAsync_TemporaryFailure_IsRetried()
    {
        var worker = new TestWorker(attempt => attempt < 3 ? throw new IOException("db down") : true);

        Assert.True(await worker.ProcessAsync(default));
        Assert.Equal(3, worker.Attempts);
    }

    [Fact]
    public async Task ProcessAsync_PermanentFailure_GivesUpAfterThreeRetries()
    {
        var worker = new TestWorker(_ => throw new IOException("db down"));

        Assert.False(await worker.ProcessAsync(default));
        Assert.Equal(4, worker.Attempts);
    }

    [Fact]
    public async Task ProcessAsync_InvalidMessage_IsNotRetried()
    {
        var worker = new TestWorker(_ => false);

        Assert.False(await worker.ProcessAsync(default));
        Assert.Equal(1, worker.Attempts);
    }

    private sealed class TestWorker(Func<int, bool> handle)
        : QueueWorker(new RabbitMqOptions { RetryDelay = TimeSpan.Zero }, "test-queue", NullLogger.Instance)
    {
        public int Attempts { get; private set; }

        protected override Task<bool> HandleAsync(ReadOnlyMemory<byte> body, CancellationToken ct) =>
            Task.FromResult(handle(++Attempts));
    }
}
