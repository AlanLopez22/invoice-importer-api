# InvoiceImporter — API

ASP.NET Core 10 backend for importing, storing, and managing Mexican SAT CFDI invoices (XML). Supports CFDI 3.2, 3.3, and 4.0. Generates branded PDFs, sends invoices by email, and stores files in S3-compatible object storage.

---

## Table of Contents

- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Running Locally](#running-locally)
  - [Option A — Docker Compose (recommended)](#option-a--docker-compose-recommended)
  - [Option B — dotnet run](#option-b--dotnet-run)
- [Configuration](#configuration)
- [Database Migrations](#database-migrations)
- [Observability](#observability)
- [API Documentation](#api-documentation)
- [Testing](#testing)

---

## Tech Stack

| Concern | Library / Technology |
|---|---|
| Framework | ASP.NET Core 10 |
| ORM | Entity Framework Core 10 + PostgreSQL (`Npgsql`) |
| Validation | FluentValidation 12 |
| Authentication | JWT Bearer + **Auth0** (RS256 / JWKS) |
| Logging | Serilog (`Serilog.AspNetCore`) |
| Observability | OpenTelemetry → OTLP Collector → Prometheus + Grafana + Jaeger |
| API Versioning | `Asp.Versioning.Http` — URL segment, query string & header |
| API Documentation | ASP.NET Core OpenAPI + **Scalar** UI |
| Localization | Custom JSON-file localizer (`en-US` / `es-MX`) |
| PDF Generation | QuestPDF (Community) + QRCoder |
| Email | MailKit / MimeKit via `IEmailSender` abstraction |
| File Storage | MinIO / Cloudflare R2 (S3-compatible) via `IStorageService` |
| Containerization | Docker (Linux, multi-stage) + docker-compose |
| Identity | Auth0 (OIDC / RS256 — no symmetric key) |
| Rate Limiting | ASP.NET Core fixed-window rate limiter |
| Health Checks | ASP.NET Core health checks + PostgreSQL probe |
| Testing | xUnit v3 + FluentAssertions + NSubstitute |
| Build | Central package management, `TreatWarningsAsErrors`, `.slnx` |

---

## Project Structure

```
invoice-importer-api/
├── src/
│   ├── InvoiceImporter.Api/          ASP.NET Core entry point, middleware, endpoint wiring
│   ├── InvoiceImporter.Features/     Vertical-slice feature code (commands, queries, handlers)
│   ├── InvoiceImporter.Domain/       Entities, value objects, domain events
│   ├── InvoiceImporter.SharedKernel/ CQRS abstractions, dispatcher, pipeline behaviors
│   ├── InvoiceImporter.Data/         EF Core DbContext, migrations, interceptors
│   ├── InvoiceImporter.Storage/      MinIO/S3 abstraction
│   └── InvoiceImporter.Notification/ Email via MailKit
├── tests/
│   └── InvoiceImporter.Tests/
├── observability/
│   ├── otel-collector.yml            OpenTelemetry Collector config
│   ├── prometheus.yml                Prometheus scrape config
│   └── grafana/provisioning/         Grafana datasource + dashboard provisioning
├── docker-compose.yml
├── Dockerfile
├── Directory.Packages.props          Central NuGet package versions
└── Directory.Build.props
```

---

## Running Locally

### Option A — Docker Compose (recommended)

Starts the full stack: PostgreSQL, MinIO, MailDev, the API, and the observability stack (OTel Collector, Jaeger, Prometheus, Grafana).

```bash
# From invoice-importer-api/
docker-compose up -d
```

Wait a few seconds for services to become healthy, then:

| Service | URL | Notes |
|---|---|---|
| API | http://localhost:8080 | REST API |
| Scalar UI | http://localhost:8080/scalar/v1 | Interactive API docs |
| MinIO Console | http://localhost:9001 | Object storage UI (`minioadmin` / `minioadmin123`) |
| MailDev | http://localhost:1080 | Catch-all SMTP inbox |
| Jaeger UI | http://localhost:16686 | Distributed traces |
| Prometheus | http://localhost:9090 | Metrics browser |
| Grafana | http://localhost:3001 | Dashboards (`admin` / `admin`) |

To stop everything:

```bash
docker-compose down
```

To stop and wipe all volumes (database, storage, Grafana):

```bash
docker-compose down -v
```

To rebuild the API image after a code change:

```bash
docker-compose up -d --build api
```

### Option B — dotnet run

Run only the infrastructure dependencies, then start the API locally:

```bash
# Start only PostgreSQL, MinIO, and MailDev
docker-compose up -d postgresql minio maildev

# From invoice-importer-api/
dotnet run --project src/InvoiceImporter.Api/InvoiceImporter.Api.csproj
```

The API will be available at `https://localhost:7111` (HTTPS) or `http://localhost:5000`.

> **Note:** When running locally without the OTel Collector, set `Observability:OtlpEndpoint` to an empty string in `appsettings.Development.json` to disable OTLP export.

---

## Configuration

All configuration is in `src/InvoiceImporter.Api/appsettings.Development.json` for local development. The base `appsettings.json` contains placeholder values only.

| Section | Key settings |
|---|---|
| `ConnectionStrings.InvoiceImporterConnection` | PostgreSQL connection string |
| `Authentication.AuthorityEndpoint` | Auth0 domain, e.g. `https://YOUR_TENANT.auth0.com/` |
| `Authentication.Audience` | Auth0 API identifier |
| `SMTP` | Host, Port, User, Password, FromEmail, EnableSSL |
| `Storage` | Endpoint, AccessKey, SecretKey, BucketName, UseSSL |
| `PdfBranding` | TopLogoPath, BottomLogoPath, CompanyName, Phone, Email, Address |
| `Cors.AllowedOrigins` | Frontend URL(s) |
| `Observability.OtlpEndpoint` | OTLP gRPC endpoint, e.g. `http://localhost:4317` (leave empty to disable) |

---

## Database Migrations

```bash
# From invoice-importer-api/ (solution root)

# Add a new migration
dotnet ef migrations add <MigrationName> \
    --project src/InvoiceImporter.Data \
    --startup-project src/InvoiceImporter.Api

# Apply migrations
dotnet ef database update \
    --project src/InvoiceImporter.Data \
    --startup-project src/InvoiceImporter.Api
```

---

## Observability

When running via Docker Compose the full observability stack is included:

```
API  ──OTLP──▶  OTel Collector  ──▶  Jaeger      (traces)   http://localhost:16686
                                ──▶  Prometheus  (metrics)  http://localhost:9090
                                                 ──▶  Grafana  http://localhost:3001
```

The API also exposes a Prometheus scrape endpoint directly at `/metrics`.

Health check: `GET /healthcheck`

---

## API Documentation

In development mode Scalar is available at:

```
http://localhost:8080/scalar/v1
```

The raw OpenAPI document is at `/openapi/v1.json`.

---

## Testing

```bash
# From invoice-importer-api/
dotnet test
```

Run a specific test:

```bash
dotnet test --filter FullyQualifiedName~ImportInvoiceHandlerTests.Handle_WithValidXml_ShouldReturnImportedInvoice
```
