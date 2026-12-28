using System.Net.Http.Json;
using System.Text.Json;

namespace DocVault.Tests.Integration;

// Epic/User-Story: "Als Nutzer lade ich ein Dokument hoch, das System erkennt
// den Text per OCR, erstellt eine KI-Zusammenfassung, und ich kann das
// Dokument danach per Volltextsuche wiederfinden."
//
// Dieser Test ist bewusst KEIN Unit-Test: er spricht die echte, laufende
// Infrastruktur an (Postgres, RabbitMQ, Elasticsearch, OCR-Worker,
// GenAI-Worker) über den normalen HTTP-Weg an, genau wie ein echter Client
// es tun würde. Voraussetzung: der Stack läuft bereits mit
// docker-compose.test.yml (Fake statt Gemini), siehe HOWTO im README
// (Basis-URL per DOCVAULT_API_BASE_URL überschreibbar, Default http://localhost:8081).
//
// Da OCR + Zusammenfassung ein paar Sekunden dauern, wird gepollt statt sofort
// zu prüfen.
[Trait("Category", "Integration")]
public class DocumentLifecycleIntegrationTests
{
    private static readonly string BaseUrl =
        Environment.GetEnvironmentVariable("DOCVAULT_API_BASE_URL") ?? "http://localhost:8081";

    private static readonly string SamplePdfPath =
        Path.Combine(AppContext.BaseDirectory, "Integration", "TestAssets", "sample.pdf");

    // Server liefert camelCase (id/status/summary); ReadFromJsonAsync ist
    // ohne das standardmäßig case-sensitiv.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task UploadOcrSummarySearch_FullUserStory_WorksEndToEnd()
    {
        using var client = new HttpClient { BaseAddress = new Uri(BaseUrl) };

        // 1. Hochladen (wie ein echter Nutzer über die UI/App)
        var title = $"Integration Test {Guid.NewGuid():N}";
        var documentId = await UploadSampleDocumentAsync(client, title);

        // 2. Warten, bis OCR + GenAI im Hintergrund fertig sind.
        //    Wichtig: der Status wechselt schon auf "Completed", sobald NUR
        //    das OCR fertig ist (siehe OcrMessageHandler) - die GenAI-
        //    Zusammenfassung läuft danach als eigener, unabhängiger Schritt
        //    über die genai-queue. Deshalb muss zusätzlich auf eine nicht-
        //    leere Summary gewartet werden, sonst prüft man zu früh.
        var finished = await PollUntilAsync(
            () => client.GetFromJsonAsync<DocumentDtoShape>($"/documents/{documentId}", JsonOptions),
            doc => doc is not null &&
                   (doc.Status == "Failed" ||
                    (doc.Status == "Completed" && !string.IsNullOrWhiteSpace(doc.Summary))),
            timeout: TimeSpan.FromSeconds(60));

        Assert.NotNull(finished);
        Assert.Equal("Completed", finished!.Status);

        // 3. Zusammenfassung wurde vom GenAI-Worker erzeugt und gespeichert
        Assert.False(string.IsNullOrWhiteSpace(finished.Summary));

        // 4. Das Dokument ist über die Volltextsuche auffindbar
        //    (OCR hat "Integration Test Document" aus der PDF erkannt)
        var searchResults = await PollUntilAsync(
            () => client.GetFromJsonAsync<List<DocumentDtoShape>>(
                $"/documents/search?q={Uri.EscapeDataString("Integration")}", JsonOptions),
            results => results is not null && results.Any(d => d.Id == documentId),
            timeout: TimeSpan.FromSeconds(30));

        Assert.NotNull(searchResults);
        Assert.Contains(searchResults!, d => d.Id == documentId);
    }

    private static async Task<Guid> UploadSampleDocumentAsync(HttpClient client, string title)
    {
        await using var fileStream = File.OpenRead(SamplePdfPath);
        using var content = new MultipartFormDataContent();
        using var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "File", "sample.pdf");
        content.Add(new StringContent(title), "Title");

        var response = await client.PostAsync("/documents", content);
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<DocumentDtoShape>(JsonOptions);
        Assert.NotNull(created);
        return created!.Id;
    }

    private static async Task<T?> PollUntilAsync<T>(
        Func<Task<T?>> fetch,
        Func<T?, bool> isDone,
        TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        T? last = default;
        while (DateTime.UtcNow < deadline)
        {
            last = await fetch();
            if (isDone(last))
            {
                return last;
            }
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
        return last;
    }

    // Schlankes DTO nur für diesen Test, statt eine Abhängigkeit auf
    // DocVault.Core.Dtos einzugehen, damit der Test wirklich wie ein externer
    // HTTP-Client prüft, was über die Leitung ankommt.
    private sealed class DocumentDtoShape
    {
        public Guid Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Summary { get; set; }
    }
}
