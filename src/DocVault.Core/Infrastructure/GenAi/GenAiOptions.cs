namespace DocVault.Core.Infrastructure.GenAi;

public class GenAiOptions
{
    public const string SectionName = "GenAi";

    public string ApiKey { get; set; } = string.Empty;

    // Nur fuer den Integrationstest: FakeSummarizer statt Gemini verwenden.
    public bool UseFake { get; set; }

    // gemini-2.5-flash ist fuer neue Nutzer nicht mehr verfuegbar. gemini-3.8-flash
    // (von Gemini selbst als Ersatz empfohlen) war beim Testen staendig ueberlastet (503) -
    // gemini-3.5-flash-lite lief zuverlaessig (Stand 2026-11-29).
    public string Model { get; set; } = "gemini-3.5-flash-lite";

    // Harte Obergrenze fuer die gespeicherte Zusammenfassung (muss zur Spalte in
    // DocVaultDbContext passen: Summary HasMaxLength(500)).
    public int MaxSummaryLength { get; set; } = 500;
}
