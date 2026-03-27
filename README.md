# InnovaTech — Clean Architecture InvoiceImporter

A `dotnet new` project invoiceimporter for fast .NET 10 Web API development, structured around **Clean Architecture** and **Vertical Slice Architecture** principles with batteries-included infrastructure: JWT auth, EF Core, CQRS, Minimal APIs, pagination, localization, audit logging, email notifications, Docker support, rate limiting, security headers, health checks, and more.

---

## Table of Contents

- [Architecture Overview](#architecture-overview)
- [Folder Structure](#folder-structure)
- [Tech Stack](#tech-stack)
- [Getting Started with Docker Compose](#getting-started-with-docker-compose)
- [Using the InvoiceImporter](#using-the-invoiceimporter)
  - [Option A — Install from local source](#option-a--install-from-local-source)
  - [Option B — Install from NuGet](#option-b--install-from-nuget)
  - [Create a New Project (CLI)](#create-a-new-project-cli)
  - [Create a New Project (Visual Studio Wizard)](#create-a-new-project-visual-studio-wizard)
- [InvoiceImporter Development](#invoiceimporter-development)
  - [Test Locally After Changes](#test-locally-after-changes)
  - [Publish to NuGet](#publish-to-nuget)
- [First Steps After Scaffolding](#first-steps-after-scaffolding)
  - [Configuration](#configuration)
  - [Database Migrations](#database-migrations)
- [Infrastructure Features](#infrastructure-features)
  - [Rate Limiting](#rate-limiting)
  - [Security Headers](#security-headers)
  - [Health Checks](#health-checks)
  - [Response Compression](#response-compression)
  - [API Documentation (Scalar)](#api-documentation-scalar)
  - [CORS](#cors)
- [Testing](#testing)
- [Managing the InvoiceImporter Install](#managing-the-invoiceimporter-install)

---

## Architecture Overview

The solution combines **Clean Architecture** (inward-pointing dependencies) with **Vertical Slice Architecture** in the application layer. Each project has a single, well-defined responsibility:

```
┌──────────────────────────────────────────────────┐
│                      Api                         │  ASP.NET Core Web API (Minimal APIs, middleware)
│──────────────────────────────────────────────────│
│                    Features                      │  Vertical slices (commands, queries, endpoints)
│──────────────────────────────────────────────────│
│      Notification          │       Data          │  Infrastructure (email, EF Core / SQL Server)
│──────────────────────────────────────────────────│
│                  SharedKernel                    │  CQRS, dispatching, validators, common types
│──────────────────────────────────────────────────│
│                    Domain                        │  Entities, value objects, domain events
└──────────────────────────────────────────────────┘
```

Dependency rule: **Domain ← SharedKernel ← {Data, Notification} ← Features ← Api**

---

## Folder Structure

```
📦 MyProject/                          ← solution root (named after your project)
 ├── .invoiceimporter.config/
 │   └── invoiceimporter.json                 ← dotnet new invoiceimporter manifest
 ├── src/
 │   ├── MyProject.Domain/             ← Enterprise business rules
 │   │   ├── Entity.cs                 ← Base entity with Id
 │   │   ├── AuditableEntity.cs        ← Created/Updated by & at
 │   │   ├── ValueObject.cs            ← Base value object
 │   │   ├── BaseEvent.cs              ← Base domain event
 │   │   ├── IDomainEvent.cs
 │   │   ├── IEntity.cs
 │   │   ├── IAuditableEntity.cs
 │   │   ├── IStatus.cs
 │   │   ├── EnabledStatus.cs          ← Active/Inactive enum
 │   │   └── AuditLog.cs               ← Audit log entity
 │   │
 │   ├── MyProject.SharedKernel/       ← CQRS, dispatching, common abstractions
 │   │   ├── Commands/                 ← ICommand, ICommandHandler
 │   │   ├── Queries/                  ← IQuery, IQueryHandler
 │   │   ├── Dispatching/              ← IDispatcher, IPipelineBehavior, DomainEventDispatcher
 │   │   ├── Common/
 │   │   │   ├── Collections/          ← ListQuery, ListResult, SortCriterion
 │   │   │   ├── Identity/             ← IUserIdentity
 │   │   │   ├── Settings/             ← AuthSettings, SmtpSettings, CorsSettings, RateLimitingSettings
 │   │   │   ├── Exceptions/           ← SettingsException
 │   │   │   ├── Result.cs             ← Discriminated union result type
 │   │   │   ├── Error.cs              ← Error model
 │   │   │   ├── ErrorType.cs
 │   │   │   └── ValidationErrorResult.cs
 │   │   ├── Extensions/               ← QueryableExtensions, ResultExtensions, etc.
 │   │   ├── RequestValidationBehavior.cs  ← FluentValidation pipeline behavior
 │   │   └── ServiceCollectionExtensions.cs
 │   │
 │   ├── MyProject.Features/           ← Vertical-slice features
 │   │   ├── Features/
 │   │   │   └── Example/              ← Example feature slice
 │   │   │       ├── Create/           ← Command, Handler, Validator, Response
 │   │   │       ├── Get/              ← Query, Handler, Validator, Response
 │   │   │       ├── ExampleEndpoints.cs  ← Minimal API route registration
 │   │   │       └── ExampleMapper.cs     ← Mapperly mapper stub
 │   │   ├── Extensions/               ← ResultExtensions
 │   │   └── IEndpointDefinition.cs
 │   │
 │   ├── MyProject.Data/               ← EF Core / SQL Server infrastructure
 │   │   ├── ApplicationDbContext.cs
 │   │   ├── ApplicationSeedDataService.cs
 │   │   ├── AuditEntry.cs
 │   │   ├── Interceptors/
 │   │   │   ├── AuditableEntityInterceptor.cs    ← Auto-fill Created/Updated fields
 │   │   │   ├── AuditLogEntityInterceptor.cs     ← Write change history to AuditLog
 │   │   │   └── DispatchDomainEventsInterceptor.cs
 │   │   └── ServiceCollectionExtension.cs
 │   │
 │   ├── MyProject.Notification/       ← Email infrastructure (SMTP)
 │   │   ├── IEmailSender.cs
 │   │   ├── EmailSender.cs
 │   │   ├── EmailSenderExtensions.cs
 │   │   └── ServiceCollectionExtension.cs
 │   │
 │   └── MyProject.Api/                ← ASP.NET Core Web API entry point
 │       ├── Filters/
 │       │   └── ExceptionHandler.cs
 │       ├── Extensions/
 │       │   ├── EndpointDefinitionExtensions.cs
 │       │   └── ObjectExtensions.cs
 │       ├── Localizers/               ← JSON-file based localization
 │       │   ├── LocalizationMiddleware.cs
 │       │   ├── JsonStringLocalizer.cs
 │       │   └── JsonStringLocalizerFactory.cs
 │       ├── Middleware/
 │       │   └── SecurityHeadersMiddleware.cs  ← CSP, X-Frame-Options, etc.
 │       ├── Services/
 │       │   └── UserIdentity.cs
 │       ├── HostingExtensions.cs      ← Service registration & pipeline setup
 │       ├── Program.cs
 │       ├── appsettings.json
 │       └── appsettings.Development.json
 ├── tests/
 │   └── MyProject.Tests/              ← xUnit + FluentAssertions + NSubstitute
 ├── InvoiceImporter.slnx                     ← XML solution format (.NET 10+)
 ├── Directory.Build.props             ← Shared build properties (TreatWarningsAsErrors)
 ├── Directory.Packages.props          ← Central package version management
 ├── global.json                       ← SDK version pinning
 ├── .editorconfig                     ← Code style & formatting rules
 ├── .gitattributes                    ← Line ending normalization
 ├── docker-compose.yml                ← SQL Server + MailDev + API
 ├── Dockerfile                        ← Multi-stage build
 ├── .dockerignore
 └── .gitignore
```

> When you scaffold a new project, every occurrence of `InvoiceImporter` in file names, folder names, and source code is automatically replaced with your chosen project name.

---

## Tech Stack

| Concern | Library / Technology |
|---|---|
| Framework | ASP.NET Core 10 |
| ORM | Entity Framework Core 10 + SQL Server |
| Validation | FluentValidation 12 |
| Object mapping | Mapperly 4 (`Riok.Mapperly`) — compile-time source generator |
| Authentication | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) + **Auth0** |
| Logging | Serilog (with `Serilog.AspNetCore`) |
| API Versioning | `Asp.Versioning.Http` — URL segment, query string & header |
| API Documentation | ASP.NET Core OpenAPI + **Scalar** interactive UI |
| Localization | Custom JSON-file based localizer |
| Email | SMTP via `IEmailSender` abstraction |
| Containerization | Docker (Linux, multi-stage build) + docker-compose |
| Identity / User management | Auth0 (OIDC / RS256 — no symmetric key required) |
| Rate Limiting | ASP.NET Core fixed-window rate limiter |
| Health Checks | ASP.NET Core health checks + SQL Server probe |
| Testing | xUnit + FluentAssertions + NSubstitute |
| Build | Central package management, `TreatWarningsAsErrors`, `.slnx` solution format |

---

## Getting Started with Docker Compose

The included `docker-compose.yml` spins up the full development stack:

```bash
docker-compose up -d
```

| Service | Port | Description |
|---|---|---|
| **api** | `8080` / `8081` (HTTPS) | The Web API |
| **sqlserver** | `1433` | SQL Server 2022 with health check |
| **maildev** | `1080` (Web UI), `1025` (SMTP) | Local email testing |

The API service waits for SQL Server to be healthy before starting. Default SA password and connection strings are configured in the compose file — override them with environment variables for production.

---

## Using the InvoiceImporter

### Option A — Install from local source

Clone or download this repository, then run from the **repository root**:

```bash
dotnet new install .
```

### Option B — Install from NuGet

Once the package has been published to NuGet.org (or a private feed), install it with:

```bash
dotnet new install InnovaTech.InvoiceImporter
```

To install a specific version:

```bash
dotnet new install InnovaTech.InvoiceImporter::1.0.0
```

---

### Create a New Project (CLI)

After installation, scaffold a new solution from any directory:

```bash
dotnet new innovatech -n MyCompany.MyApi
```

| Flag | Description |
|---|---|
| `-n` / `--name` | Project name. Replaces all occurrences of `InvoiceImporter` in files, folders and namespaces. |
| `-o` / `--output` | Output directory (defaults to current directory). |

**Example — full workflow:**

```bash
mkdir C:\Projects\Acme.OrdersApi
cd C:\Projects\Acme.OrdersApi
dotnet new innovatech -n Acme.OrdersApi
```

This produces:

```
Acme.OrdersApi/
 ├── src/
 │   ├── Acme.OrdersApi.Domain/
 │   ├── Acme.OrdersApi.SharedKernel/
 │   ├── Acme.OrdersApi.Features/
 │   ├── Acme.OrdersApi.Data/
 │   ├── Acme.OrdersApi.Notification/
 │   └── Acme.OrdersApi.Api/
 ├── tests/
 │   └── Acme.OrdersApi.Tests/
 └── Acme.OrdersApi.slnx
```

### Create a New Project (Visual Studio Wizard)

1. Open Visual Studio and select **Create a new project**.
2. In the search box type **InnovaTech**, or filter by language **C#** and type **Web**.
3. Select **InnovaTech — Clean Architecture** and click **Next**.
4. Fill in the **Project name** field — this value replaces every occurrence of `InvoiceImporter` across the generated solution.
5. Click **Create**.

> The invoiceimporter appears in the wizard automatically after running `dotnet new install` (Option A or B above). No Visual Studio extension is required.

---

## InvoiceImporter Development

Use the commands below when you modify the invoiceimporter itself and want to test or publish the updated version.

### Test Locally After Changes

Uninstall the previous version, reinstall from the updated source, and scaffold a test project:

```bash
# 1. Uninstall the current version
dotnet new uninstall InnovaTech.InvoiceImporter

# 2. Reinstall from the current folder
dotnet new install .

# 3. Scaffold and verify
dotnet new innovatech -n TestProject -o C:\Temp\TestProject
```

### Publish to NuGet

To distribute the invoiceimporter via NuGet.org you first need to create a invoiceimporter pack project (`InnovaTech.InvoiceImporter.csproj`) at the repository root. Once in place:

```bash
# 1. Pack (increment <PackageVersion> in InnovaTech.InvoiceImporter.csproj beforehand)
dotnet pack InnovaTech.InvoiceImporter.csproj --configuration Release

# 2. Push to NuGet.org
dotnet nuget push .\bin\Release\InnovaTech.InvoiceImporter.1.0.0.nupkg `
    --api-key <YOUR_NUGET_API_KEY> `
    --source https://api.nuget.org/v3/index.json
```

For a private Azure Artifacts feed, replace the `--source` URL with your feed endpoint and use a PAT as the API key.

---

## First Steps After Scaffolding

### Configuration

Open `src/MyProject.Api/appsettings.json` and fill in:

```json
{
  "ConnectionStrings": {
    "MyProjectConnection": "Server=.;Database=MyProjectDb;User ID=sa;Password=<password>;MultipleActiveResultSets=true;Encrypt=False"
  },
  "Authentication": {
    "AuthorityEndpoint": "https://YOUR_TENANT.auth0.com/",
    "Audience": "YOUR_AUTH0_API_IDENTIFIER"
  },
  "SMTP": {
    "Host": "smtp.example.com",
    "Port": 587,
    "User": "user@example.com",
    "Password": "<password>",
    "FromEmail": "no-reply@example.com",
    "FromDisplay": "MyProject",
    "EnableSSL": true,
    "Timeout": 10000
  },
  "Cors": {
    "AllowedOrigins": [ "https://localhost:4200" ]
  },
  "RateLimiting": {
    "PermitLimit": 100,
    "WindowInSeconds": 60
  }
}
```

#### Auth0 Setup

The invoiceimporter uses Auth0 as the identity provider. Tokens are validated via **RS256 + JWKS auto-discovery** — no symmetric secret key is stored in the app.

**Step 1 — Create an Auth0 API**

1. Go to [Auth0 Dashboard](https://manage.auth0.com) → **Applications → APIs → Create API**.
2. Set a **Name** and an **Identifier** (this becomes your `Audience`, e.g. `https://myproject.api`).
3. Leave the signing algorithm as **RS256**.

**Step 2 — Fill in `appsettings.json`**

| Key | Where to find it | Example |
|---|---|---|
| `AuthorityEndpoint` | Auth0 Dashboard → your API → **Quick Start** | `https://my-tenant.auth0.com/` |
| `Audience` | Auth0 Dashboard → your API → **Identifier** | `https://myproject.api` |

> The trailing slash in `AuthorityEndpoint` is required — it must match the issuer claim Auth0 embeds in tokens.

**Step 3 — Role-based access (optional)**

Auth0 does not include roles in tokens by default. To enable it:

1. Auth0 Dashboard → **Actions → Flows → Login**.
2. Add a custom action with:
   ```js
   exports.onExecutePostLogin = async (event, api) => {
     const namespace = 'https://YOUR_NAMESPACE';
     api.accessToken.setCustomClaim(`${namespace}/roles`, event.authorization?.roles ?? []);
   };
   ```
3. Update `RoleClaimType` in `HostingExtensions.cs` to match the namespace:
   ```csharp
   RoleClaimType = "https://YOUR_NAMESPACE/roles"
   ```

### Database Migrations

Open the **Package Manager Console** in Visual Studio (or use the .NET CLI) and target the `Data` project:

**Package Manager Console:**

```powershell
Add-Migration InitialCreate -Context ApplicationDbContext -o Migrations
Update-Database -Context ApplicationDbContext
```

**.NET CLI (from the solution root):**

```bash
dotnet ef migrations add InitialCreate \
    --project src/MyProject.Data \
    --startup-project src/MyProject.Api \
    --context ApplicationDbContext \
    --output-dir Migrations

dotnet ef database update \
    --project src/MyProject.Data \
    --startup-project src/MyProject.Api \
    --context ApplicationDbContext
```

---

## Infrastructure Features

### Rate Limiting

The API uses a **fixed-window rate limiter** configured via `appsettings.json`:

```json
{
  "RateLimiting": {
    "PermitLimit": 100,
    "WindowInSeconds": 60
  }
}
```

When the limit is exceeded, the API returns `429 Too Many Requests`. Apply the policy to specific endpoints with `.RequireRateLimiting("fixed")`.

### Security Headers

In non-development environments, the following security headers are automatically applied:

- `Referrer-Policy: strict-origin-when-cross-origin`
- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: DENY`
- `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`
- `X-Permitted-Cross-Domain-Policies: none`
- `Permissions-Policy` — disables camera, microphone, geolocation, etc.
- `Strict-Transport-Security` (HSTS)

### Health Checks

The `/healthcheck` endpoint returns structured JSON including SQL Server connectivity:

```json
{
  "status": "Healthy",
  "duration": 42.5,
  "entries": [
    {
      "name": "sqlserver",
      "status": "Healthy",
      "duration": 12.3,
      "description": null
    }
  ]
}
```

### Response Compression

HTTP response compression is enabled for HTTPS requests, reducing payload sizes for API responses.

### API Documentation (Scalar)

In development, the API exposes an interactive **Scalar** documentation UI. After starting the app, navigate to:

```
https://localhost:<port>/scalar/v1
```

The underlying OpenAPI document is available at `/openapi/v1.json`.

### CORS

Cross-origin resource sharing is configured via `appsettings.json`:

```json
{
  "Cors": {
    "AllowedOrigins": [ "https://localhost:4200", "https://myapp.com" ]
  }
}
```

Supports any header, any method, credentials, and exposes `Content-Disposition` for file downloads.

---

## Testing

The solution includes a test project (`tests/MyProject.Tests/`) using **xUnit**, **FluentAssertions**, and **NSubstitute**.

Run all tests:

```bash
dotnet test
```

The test suite covers:

- **Domain** — Entity identity, domain events, value object equality, `EnabledStatus` conversions
- **SharedKernel** — `Result`/`Error` types, `RequestValidationBehavior` pipeline, `SortCriteriaHelper`, `PrincipalExtensions`, `ResultExtensions`, `ListResult`, `ValidationErrorResult`, settings validation (`AuthSettings`, `SmtpSettings`, `CorsSettings`, `RateLimitingSettings`)

---

## Managing the InvoiceImporter Install

```bash
# List all installed dotnet new invoiceimporters
dotnet new list

# Verify the InnovaTech invoiceimporter is registered
dotnet new list innovatech

# Uninstall the invoiceimporter
dotnet new uninstall InnovaTech.InvoiceImporter
```
