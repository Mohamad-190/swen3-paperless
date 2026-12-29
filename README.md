# DocVault

DocVault is a self-hosted document management system: upload scanned documents or PDFs, and the system automatically extracts their text (OCR), generates an AI summary, and makes them fully searchable — all through an event-driven, microservice-style backend.

Built as a university project (SWEN3) over six sprints, from the initial REST API and database design up to OCR processing, full-text search, an AI summarization pipeline and batch processing, plus a React Native companion app.

## Features

- **Upload & manage documents** — organize documents in folders, tag them, update or delete them
- **Automatic OCR** — scanned PDFs/images are converted to searchable text (Ghostscript + Tesseract)
- **AI-generated summaries** — each document gets a short summary via the Google Gemini API, so you know what it's about at a glance
- **Full-text search** — fuzzy search across titles, filenames, and OCR'd content (Elasticsearch)
- **Background processing** — uploads return instantly; OCR and summarization happen asynchronously via message queues, so a slow or failing AI call never blocks the upload
- **Web UI** and a **React Native mobile client** (Expo), both talking to the same REST API

## Architecture

```
                 ┌──────────────┐        ┌──────────────┐
  Upload  ─────▶ │   WebApi     │──────▶ │  ocr-queue    │
                 │ (ASP.NET)    │        │  (RabbitMQ)   │
                 └──────────────┘        └──────┬───────┘
                        │                       ▼
                        │                ┌──────────────┐
                        │                │  OCR Worker   │
                        │                │ (Ghostscript  │
                        │                │  + Tesseract) │
                        │                └──────┬───────┘
                        │                       │ text indexed
                        │                       ▼
                        │                ┌──────────────┐      ┌──────────────┐
                        │                │ Elasticsearch │      │ genai-queue   │
                        │                └──────────────┘◀─────│  (RabbitMQ)   │
                        │                                      └──────┬───────┘
                        │                                             ▼
                        │                                      ┌──────────────┐
                        │                                      │ GenAI Worker  │
                        ▼                                      │ (Google       │
                 ┌──────────────┐                              │  Gemini API)  │
                 │  PostgreSQL   │◀─────────────────────────────┘ summary (via summary-queue and WebApi)
                 │ (metadata)    │
                 └──────────────┘

  File content ──▶ RustFS (S3-compatible object storage)
```

Each processing step runs as its own worker, decoupled via RabbitMQ queues. This means a slow AI response or a transient OCR failure never blocks the upload request itself — the document is immediately usable, and status/summary fields update once each background step completes.

Diagrams, design decisions and the test strategy are described in [docs/ARCHITEKTUR.md](docs/ARCHITEKTUR.md) (German).

## Tech stack

| Layer | Technology |
|---|---|
| Backend API | ASP.NET Core (.NET 10), Entity Framework Core |
| Database | PostgreSQL |
| Object storage | RustFS (S3-compatible) |
| Messaging | RabbitMQ |
| Search | Elasticsearch, Kibana |
| OCR | Ghostscript + Tesseract |
| AI summarization | Google Gemini API |
| Web frontend | HTML/CSS/vanilla JS |
| Mobile app | React Native + Expo (TypeScript) |
| Testing | xUnit, NSubstitute, end-to-end integration tests |
| Infrastructure | Docker Compose |

## Project structure

```
src/
  DocVault.WebApi/       REST API, controllers, exception handling
  DocVault.Core/         Domain model, EF Core, repositories, service agents
                         (messaging, storage, search, GenAI) and their options/exceptions
  DocVault.OcrWorker/    Background service: Ghostscript + Tesseract OCR pipeline
  DocVault.GenAiWorker/  Background service: fetches OCR text, calls Gemini, sends the summary to the WebApi
  DocVault.BatchService/ Scheduled import of XML access logs
  DocVault.UI/           Web frontend
mobile-app/              React Native (Expo) client for the same REST API
tests/DocVault.Tests/    Unit tests + end-to-end integration tests
docker-compose.yml       Full stack orchestration
```

## Getting started

Requirements: Docker Desktop.

1. Optional: copy the environment template and fill in your own values (without `.env`, defaults are used):
   ```
   cp .env.example .env
   ```
   (`GEMINI_API_KEY` needs a free key from [Google AI Studio](https://aistudio.google.com/) — the app works without it, just without AI summaries.)

2. Start the full stack:
   ```
   docker compose up -d
   ```

3. Open the web UI at `http://localhost` and the API directly at `http://localhost:8080` or `http://localhost:8081`.

### Batch import of access logs

The `batch` container imports XML access logs of external systems every day at 01:00. Schedule, folder and file name pattern are configured in `docker-compose.yml` (`Batch__*`).

```xml
<accessLog source="external-portal" date="2026-12-28">
  <entry documentId="3f2b8c1e-6a0d-4a55-9a53-0c7f1f0f9a11" accessCount="12" />
</accessLog>
```

To try it out:

1. Set `BATCH_CRON=0/30 * * * * ?` (every 30 seconds) in `.env` and run `docker compose up -d`.
2. Copy the files from `batch/samples` to `batch/input`. After the next run they are in `batch/archive`.
3. Query the result:
   ```
   docker compose exec db psql -U docvault -d docvault -c 'SELECT * FROM "AccessStatistics";'
   ```

Entries for the same document, date and source are updated, so importing a file twice creates no duplicates. Unreadable files stay in `batch/input` and are logged.

### Running the mobile app

```
cd mobile-app
npm install
npx expo start
```

Scan the QR code with the Expo Go app on your phone. Since the phone is a separate device, set the backend's LAN IP (not `localhost`) in `mobile-app/src/config/config.ts`.

### Running the tests

Unit tests (requires the .NET 10 SDK, no Docker):

```
dotnet test tests/DocVault.Tests --filter "Category!=Integration"
```

#### HOWTO: integration test

The integration test covers the full user story (upload → OCR → summary → search) against the running services. Only Gemini is replaced by a fake (`docker-compose.test.yml`), so no API key is needed.

Requirements: Docker Desktop and the .NET 10 SDK.

1. Start the stack with the fake and wait until all containers are running:
   ```
   docker compose -f docker-compose.yml -f docker-compose.test.yml up -d --build
   ```
2. Run the test:
   ```
   dotnet test tests/DocVault.Tests --filter "Category=Integration"
   ```
   Expected result: `Passed! - Failed: 0, Passed: 1`
3. Switch back to Gemini:
   ```
   docker compose up -d
   ```

## Design notes

A few decisions worth calling out:

- **Service agent pattern**: every external system (messaging, storage, search, GenAI) is accessed through an interface in `Core/ServiceAgents`, with a concrete implementation, its own `Options` class, and its own exception type. All exceptions funnel through a single `GlobalExceptionHandler` that maps them to proper HTTP status codes.
- **Idempotent message handlers**: both the OCR and GenAI handlers check the document's current state before processing, so a redelivered RabbitMQ message (which can happen) never does duplicate work.
- **No secrets in code**: API keys and credentials are only ever injected via environment variables, never hardcoded or committed.

## Use of AI tools

The smartphone app and the pull requests #45 to #52 and #54 were created with AI coding tools (Claude Code).
