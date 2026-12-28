using DocVault.Core.Infrastructure.Repositories;
using Microsoft.Extensions.Options;
using Quartz;

namespace DocVault.BatchService;

// Wird von Quartz nach Zeitplan gestartet: liest alle passenden Dateien aus dem Input-Ordner,
// speichert die Zugriffe in PostgreSQL und verschiebt die Datei danach ins Archiv.
[DisallowConcurrentExecution]
public sealed class AccessLogImportJob : IJob
{
    private readonly IAccessLogParser _parser;
    private readonly IAccessStatisticRepository _repository;
    private readonly BatchOptions _options;
    private readonly ILogger<AccessLogImportJob> _logger;

    public AccessLogImportJob(
        IAccessLogParser parser,
        IAccessStatisticRepository repository,
        IOptions<BatchOptions> options,
        ILogger<AccessLogImportJob> logger)
    {
        _parser = parser;
        _repository = repository;
        _options = options.Value;
        _logger = logger;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken)
    {
        await ImportAsync(cancellationToken);
    }

    public async Task ImportAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(_options.InputFolder);
        Directory.CreateDirectory(_options.ArchiveFolder);

        var files = Directory.GetFiles(_options.InputFolder, _options.FilePattern);
        _logger.LogInformation("Batch started, {FileCount} file(s) found in {Folder}", files.Length, _options.InputFolder);

        foreach (var file in files)
        {
            try
            {
                await ImportFileAsync(file, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Datei bleibt im Input-Ordner liegen, die uebrigen Dateien werden trotzdem verarbeitet.
                _logger.LogError(ex, "Importing {File} failed", Path.GetFileName(file));
            }
        }
    }

    private async Task ImportFileAsync(string file, CancellationToken ct)
    {
        var fileName = Path.GetFileName(file);

        await using (var stream = File.OpenRead(file))
        {
            var statistics = _parser.Parse(stream);
            await _repository.UpsertAsync(statistics, ct);
            _logger.LogInformation("Imported {Count} access statistic(s) from {File}", statistics.Count, fileName);
        }

        // Erst nach dem Speichern archivieren: bei einem Fehler wird die Datei beim naechsten Lauf erneut gelesen.
        File.Move(file, Path.Combine(_options.ArchiveFolder, fileName), overwrite: true);
    }
}
