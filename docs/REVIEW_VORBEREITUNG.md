# Review-Vorbereitung

Pfade ohne Präfix liegen in `src/DocVault.Core`. Diagramme: [ARCHITEKTUR.md](ARCHITEKTUR.md).

**1. Was passiert vom Klick auf „Upload“ bis zum Suchtreffer?**
`dashboard.js` prüft Datei und Titel und schickt sie an `DocumentController.Upload`. `DocumentService.CreateAsync` validiert, legt die Datei im Object Storage ab, speichert das Dokument und schickt eine Nachricht an die `ocr-queue`. `OcrMessageHandler` lädt die Datei, erkennt den Text und schreibt ihn in Elasticsearch. Ab dann findet ihn `ElasticsearchIndexer.SearchAsync`. Danach erstellt der GenAI-Worker die Zusammenfassung und schickt sie über die `summary-queue` zurück. Der REST-Server speichert sie (`SummaryQueueWorker` → `DocumentService.SaveSummaryAsync`).

**2. Warum drei Schichten und drei Objektarten? Was macht der Mapper?**
Jede Schicht lässt sich ändern, ohne die anderen anzupassen: DTOs sind der Vertrag nach außen, BL-Entitäten (`BusinessEntities/`) tragen die Regeln, DAL-Entitäten (`Model/`) das Tabellenschema. Der Mapper kopiert die Werte dazwischen (`Mapping/EntityMapper.cs`, `Mapping/DtoMapper.cs`). Mapperly erzeugt diesen Code beim Kompilieren.

**3. Dependency Inversion und Dependency Injection? Lebensdauern?**
Inversion ist das Prinzip: Services hängen von `IDocumentRepository` ab, nicht von der EF-Klasse. Injection ist die Technik: der Container übergibt die Implementierung im Konstruktor (`DocVault.WebApi/Program.cs`). *Scoped*: `DbContext`, Repositories, Services, also einmal pro Request. *Singleton*: RabbitMQ-, S3- und Elasticsearch-Clients, weil sie Verbindungen wiederverwenden, sowie Validatoren. *Transient*: der typisierte `HttpClient` für Gemini. Worker öffnen pro Nachricht einen eigenen Scope (`OcrMessageHandler.HandleAsync`).

**4. Warum Repository Pattern, obwohl `DbContext` schon Unit of Work ist?**
Die Business-Schicht bleibt frei von EF, Services sind ohne Datenbank testbar, und Abfragen stehen an einer Stelle (`Infrastructure/Repositories`).

**5. Warum RabbitMQ statt direkter Aufrufe? Exchange, Queue, Binding, Ack, Dead Letter?**
OCR dauert Sekunden, der Upload soll nicht warten. Nachrichten überleben auch einen Ausfall des Workers. Wir verwenden die Default-Exchange: Sie leitet über den Routing-Key direkt an die gleichnamige Queue, ein eigenes Binding ist nicht nötig. Ein *Ack* bestätigt die Verarbeitung erst am Ende (`Infrastructure/Messaging/QueueWorker.cs`). Nicht verarbeitbare Nachrichten landen in `ocr-queue.dead`, `genai-queue.dead` bzw. `summary-queue.dead` (`QueueTopology.cs`).

**6. RabbitMQ oder Kafka?**
RabbitMQ verteilt Aufgaben und löscht bestätigte Nachrichten. Kafka ist ein Log, das Ereignisse aufbewahrt und mehrfach lesbar macht, gedacht für hohe Datenmengen. Wir verteilen einzelne Aufgaben, dafür reicht RabbitMQ.

**7. Was passiert, wenn ein Worker mitten in der Verarbeitung abstürzt?**
Ohne Ack stellt RabbitMQ die Nachricht erneut zu. Die Handler prüfen vorher den Stand: Ein Dokument mit Status `Completed` wird nicht nochmals erkannt, eine vorhandene Zusammenfassung nicht neu erzeugt.

**8. Warum Object Storage statt PDF in der Datenbank?**
Große Dateien blähen Datenbank und Backups auf. Object Storage ist dafür gebaut und liefert Streams. In PostgreSQL steht nur der `ObjectKey`.

**9. Warum Elasticsearch statt SQL `LIKE`?**
`LIKE '%wort%'` durchsucht jede Zeile, verzeiht keine Tippfehler und sortiert nicht nach Relevanz. Elasticsearch führt einen invertierten Index: Wort → Dokumente. Ein Analyzer zerlegt Text in Wörter und schreibt sie klein. `text`-Felder werden so zerlegt, `keyword`-Felder bleiben als Ganzes für exakte Vergleiche. *Fuzzy* erlaubt wenige abweichende Zeichen, „Helo“ findet „Hello“ (`Infrastructure/Search/ElasticsearchIndexer.cs`, `Fuzziness("AUTO")`).

**10. Wie bleiben PostgreSQL, Object Storage und Elasticsearch konsistent?**
Es gibt keine gemeinsame Transaktion, sondern *Eventual Consistency*. Die Reihenfolge der Schritte begrenzt den Schaden: beim Upload zuerst die Datei, beim Löschen die Datenbank zuletzt (`Services/DocumentService.cs`). Alternativen: *Outbox* (Nachricht in derselben DB-Transaktion speichern), *Saga* (Gegenaktionen bei Fehlern), *2PC* (gemeinsamer Commit, langsam und von diesen Systemen nicht unterstützt).

**11. Welche Stability Patterns gibt es? Zustände des Circuit Breakers?**
Retry mit Backoff und Dead-Letter-Queue in `QueueWorker.cs`; Timeout, Retry und Circuit Breaker für Gemini in `DocVault.GenAiWorker/Program.cs`; Bulkhead durch getrennte Worker; Backpressure durch `prefetchCount: 1`; Healthchecks in `docker-compose.yml`. Der Breaker ist *geschlossen* (Aufrufe laufen), *offen* (Aufrufe scheitern sofort, bei uns 30 s) oder *halb offen* (ein Probeaufruf entscheidet).

**12. Was passiert bei Gemini-Ausfall, Rate Limit oder Prompt Injection? Was bewirkt `temperature`?**
429 und 5xx werden wiederholt, danach geht die Nachricht in die Dead-Letter-Queue. Das Dokument bleibt `Completed` und suchbar, nur ohne Zusammenfassung. Gegen Prompt Injection ist der Dokumenttext im Prompt als Inhalt markiert (`Infrastructure/GenAi/GeminiSummarizer.cs`), das senkt das Risiko, schließt es aber nicht aus. Die Antwort wird nur als Text angezeigt. `temperature` steuert den Zufall der Antwort: niedrig ist gleichmäßiger, hoch abwechslungsreicher. Wir setzen sie nicht, es gilt der Standard des Modells.

**13. Unterschied Unit- und Integrationstest?**
Unit-Tests prüfen eine Klasse, die Abhängigkeiten sind gemockt (`tests/DocVault.Tests/Services`). Der Integrationstest (`tests/DocVault.Tests/Integration`) läuft gegen die echten Container, ersetzt ist nur Gemini (`docker-compose.test.yml`).

**14. Wie verhindert der Batch doppelte Importe? Batch oder Echtzeit?**
`AccessStatisticRepository.UpsertAsync` aktualisiert vorhandene Einträge zu Dokument, Datum und Quelle, ein Unique-Index sichert das ab. Archiviert wird erst nach dem Speichern (`src/DocVault.BatchService/AccessLogImportJob.cs`). Batch passt, weil die Logs einmal täglich als Datei kommen; Echtzeit lohnt sich nur, wenn sofort reagiert werden muss.

**15. Warum reicht `depends_on` allein nicht? Image, Container, Volume, Multi-Stage?**
`depends_on` wartet nur auf den Start des Containers, nicht darauf, dass der Dienst bereit ist. Darum `condition: service_healthy` und Verbindungsversuche im Code (`QueueWorker.ConnectAsync`). Ein Image ist die Vorlage, ein Container die laufende Instanz, ein Volume behält Daten über den Container hinaus. Multi-Stage-Builds bauen mit dem SDK und liefern nur die Runtime aus.

**16. Welche DDD-Begriffe passen?**
*Entity*: `Document`, `Folder` und `Tag` haben eine eigene ID. *Aggregate Root*: `Document` mit seinen Tag-Zuordnungen, geändert über das `DocumentRepository`. *Value Object*: Kandidaten wären Dateityp und Dateigröße, wir haben keine eigenen umgesetzt.

**17. Eigener Use Case und zusätzliche Entitäten?**
Dokumente in Ordnern organisieren (`Folder`, 1:n) und verschlagworten (`Tag`, m:n über `DocumentTags`). Durchgängig von `document-detail.js` über `TagController`, `TagService` und `TagRepository` bis PostgreSQL.

**18. Welche Entscheidung würdet ihr heute anders treffen?**
Beantwortet jedes Teammitglied selbst.
