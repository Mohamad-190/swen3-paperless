using DocVault.Core.Infrastructure;
using DocVault.Core.Infrastructure.GenAi;
using DocVault.Core.Infrastructure.Messaging;
using DocVault.Core.Infrastructure.Repositories;
using DocVault.Core.Infrastructure.Search;
using DocVault.Core.ServiceAgents;
using DocVault.GenAiWorker;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Sockets;

var builder = Host.CreateApplicationBuilder(args);

// Gleiche RabbitMQ-Konfiguration wie WebApi/OcrWorker, nur eine andere Queue (genai-queue)
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.Configure<GenAiQueueOptions>(builder.Configuration.GetSection(GenAiQueueOptions.SectionName));
builder.Services.AddSingleton<ISummaryQueuePublisher, RabbitMqSummaryPublisher>();

// Gleiche DB wie die anderen Services, nur zum Lesen: gibt es das Dokument noch, hat es schon eine Zusammenfassung?
builder.Services.AddDbContext<DocVaultDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DocVaultDb")));
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();

// Elasticsearch, um den per OCR erkannten Text wieder abzurufen
builder.Services.Configure<ElasticsearchOptions>(builder.Configuration.GetSection(ElasticsearchOptions.SectionName));
builder.Services.AddSingleton<ISearchIndexer, ElasticsearchIndexer>();

// Gemini: typisierter HttpClient, damit der ApiKey nicht manuell verwaltet werden muss.
// ConnectCallback erzwingt IPv4: in manchen Docker-Desktop-Setups (WSL2) ist der IPv6-Weg
// zu googleapis.com kaputt, worauf HttpClient minutenlang haengt statt sofort auf IPv4
// auszuweichen (curl macht das automatisch, .NET standardmaessig nicht zuverlaessig).
builder.Services.Configure<GenAiOptions>(builder.Configuration.GetSection(GenAiOptions.SectionName));
var gemini = builder.Services.AddHttpClient<IGenAiSummarizer, GeminiSummarizer>()
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        ConnectTimeout = TimeSpan.FromSeconds(10),
        ConnectCallback = async (context, ct) =>
        {
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, AddressFamily.InterNetwork, ct);
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(addresses[0], context.DnsEndPoint.Port, ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    });

// Timeout, Retry mit exponentiellem Backoff (429/5xx) und Circuit Breaker fuer den Gemini-Aufruf.
gemini.AddStandardResilienceHandler(options =>
{
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(25);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(90);
    // Nach 5 Aufrufen mit mindestens 50 % Fehlern pausiert der Breaker neue Aufrufe fuer 30 s.
    options.CircuitBreaker.MinimumThroughput = 5;
    options.CircuitBreaker.FailureRatio = 0.5;
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
    options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
});

if (builder.Configuration.GetValue<bool>($"{GenAiOptions.SectionName}:{nameof(GenAiOptions.UseFake)}"))
    builder.Services.AddSingleton<IGenAiSummarizer, FakeSummarizer>();

builder.Services.AddSingleton<IGenAiMessageHandler, GenAiMessageHandler>();
builder.Services.AddHostedService<GenAiQueueWorker>();

builder.Build().Run();
