namespace DocVault.BatchService;

public class BatchOptions
{
    public const string SectionName = "Batch";

    // Quartz-Format: Sekunde Minute Stunde Tag Monat Wochentag. Standard: taeglich um 01:00.
    public string Cron { get; set; } = "0 0 1 * * ?";
    public string InputFolder { get; set; } = "batch/input";
    public string ArchiveFolder { get; set; } = "batch/archive";
    public string FilePattern { get; set; } = "access-log-*.xml";
}
