# Architektur und Entscheidungen

## Komponenten

```mermaid
flowchart LR
    Browser --> UI["ui (nginx) :80"]
    App["Smartphone-App"] --> API
    UI --> API["webapi :8080 / :8081"]
    API --> DB[("PostgreSQL")]
    API --> S3[("RustFS (S3)")]
    API --> ES[("Elasticsearch")]
    API -->|ocr-queue| OCR["ocr-worker"]
    OCR --> S3
    OCR --> ES
    OCR --> DB
    OCR -->|genai-queue| AI["genai-worker"]
    AI --> ES
    AI -->|summary-queue| API
    AI -->|liest| DB
    AI --> Gemini["Google Gemini"]
    Files["XML-Zugriffslogs"] --> Batch["batch"]
    Batch --> DB
    Kibana["kibana :5601"] --> ES
```

Alle drei Queues laufen über RabbitMQ.

## Schichten

```mermaid
flowchart TB
    subgraph Facade["Webservice-Facade (DocVault.WebApi)"]
        Controller --- DTO
    end
    subgraph BL["Business Layer (Core: Services, BusinessEntities, Validation)"]
        Services --- BE["BL-Entitäten"]
        Services --- Validatoren
    end
    subgraph DAL["Data Access Layer (Core: Infrastructure, Model)"]
        Repositories --- DE["DAL-Entitäten (EF Core)"]
    end
    subgraph SA["Service-Agents (Core: ServiceAgents, Infrastructure)"]
        Agents["Storage, Suche, Queues, GenAI"]
    end
    Facade -->|IDocumentService ...| BL
    BL -->|IDocumentRepository ...| DAL
    BL -->|IDocumentStorage ...| SA
```

`DtoMapper` übersetzt BL-Entitäten in DTOs, `EntityMapper` DAL- in BL-Entitäten und zurück.

## Ablauf eines Uploads

```mermaid
sequenceDiagram
    actor Nutzer
    participant API as webapi
    participant S3 as RustFS
    participant DB as PostgreSQL
    participant MQ as RabbitMQ
    participant OCR as ocr-worker
    participant ES as Elasticsearch
    participant AI as genai-worker
    participant G as Gemini
    Nutzer->>API: POST /documents
    API->>API: validieren
    API->>S3: Datei speichern
    API->>DB: Dokument (Uploaded)
    API->>MQ: ocr-queue
    API-->>Nutzer: 201 Created
    MQ->>OCR: Nachricht
    OCR->>S3: Datei laden
    OCR->>OCR: Ghostscript + Tesseract
    OCR->>ES: Text indexieren
    OCR->>DB: Status Completed
    OCR->>MQ: genai-queue
    MQ->>AI: Nachricht
    AI->>ES: Text laden
    AI->>G: zusammenfassen
    AI->>MQ: summary-queue
    MQ->>API: Zusammenfassung
    API->>DB: Summary speichern
```

## ER-Modell

```mermaid
erDiagram
    Folders |o--o{ Documents : enthält
    Documents ||--o{ DocumentTags : hat
    Tags ||--o{ DocumentTags : hat
    Documents {
        uuid Id PK
        string Title
        string FileName
        string ContentType
        bigint FileSize
        string ObjectKey
        string Summary
        string Status
        timestamp UploadedAt
        timestamp UpdatedAt
        uuid FolderId FK
    }
    Folders {
        uuid Id PK
        string Name
        string Description
        timestamp CreatedAt
    }
    Tags {
        uuid Id PK
        string Name UK
        string Color
    }
    DocumentTags {
        uuid DocumentsId PK, FK
        uuid TagsId PK, FK
    }
    AccessStatistics {
        uuid Id PK
        uuid DocumentId
        date AccessDate
        string Source
        int AccessCount
    }
```

`AccessStatistics` ist eindeutig je Dokument, Datum und Quelle.

## Entscheidungen

| Entscheidung | Grund | Nachteil |
|---|---|---|
| OCR und Zusammenfassung asynchron über RabbitMQ | Der Upload antwortet sofort, ein Ausfall von OCR oder Gemini blockiert ihn nicht | Ergebnis ist erst später da, die Clients müssen neu laden |
| Eigene Queue und eigener Worker für GenAI | Fällt Gemini aus, bleiben Dokumente erkannt und suchbar | Ein Container mehr |
| Retry mit Backoff, danach Dead-Letter-Queue | Kurze Störungen heilen von selbst, dauerhafte gehen nicht verloren | Nachrichten in der Dead-Letter-Queue muss jemand prüfen |
| Dateien im Object Storage statt in PostgreSQL | Die Datenbank bleibt klein, Dateien werden als Stream gelesen | Zwei Speicher müssen zusammenpassen |
| RustFS statt MinIO | S3-kompatibel, der Code verwendet nur die S3-Schnittstelle und ist nicht an RustFS gebunden | Weicht von der Angabe ab |
| Löschen: Index, dann Datei, dann Datenbank | Schlägt ein Schritt fehl, bleibt das Dokument sichtbar und das Löschen ist wiederholbar | Keine echte Transaktion über alle drei Systeme |
| Mapperly als Mapper | Erzeugt Code beim Kompilieren, fehlende Zuordnungen fallen beim Build auf | Eigene Attribute nötig |
| Batch-Einträge ohne Fremdschlüssel auf `Documents` | Die Logs kommen von außen und können gelöschte Dokumente enthalten | Datenbank prüft die ID nicht |

## Teststrategie

| Ebene | Was | Wie |
|---|---|---|
| Unit | Services, Controller, Handler, Batch, Gemini-Client | xUnit, Abhängigkeiten mit NSubstitute gemockt |
| Unit mit In-Memory-Datenbank | Repositories und Mapping | EF Core InMemory |
| Integration | User Story Upload → OCR → Zusammenfassung → Suche | Laufender Compose-Stack, nur Gemini durch einen Fake ersetzt |

Alle Tests laufen in der CI bei jedem Pull Request. Ziel ist eine Zeilen-Coverage über 70 %. Die Adapter zu Elasticsearch, RabbitMQ und RustFS deckt der Integrationstest ab, sie zählen in der Coverage als nicht getestet.
