# survey-platform

## Project Overview

Survey and feedback platform built with ASP.NET Core, PostgreSQL, Angular, and TypeScript. In development, with planned support for versioned surveys, Arabic and English forms, scheduled notifications, NPS dashboards, and AI comment analysis.

## Features

The backend currently contains an empty ASP.NET Core host and three class libraries:

- `SurveyPlatform.Api`: HTTP host and composition root; references Application and Infrastructure.
- `SurveyPlatform.Application`: use cases and interfaces; references Domain.
- `SurveyPlatform.Domain`: domain models and business rules; no project dependencies.
- `SurveyPlatform.Infrastructure`: persistence and integration implementations; references Application.

The persistence foundation includes a PostgreSQL DbContext, GUID entity identifiers, automatic UTC creation/update auditing, and an empty initial migration. No business tables, endpoints, authentication, or Angular applications are implemented yet. Audit actor identifiers are nullable for anonymous and system operations; authenticated request identities will be used once authentication is configured.

## Setup

Install the .NET 10 SDK (created and verified with SDK 10.0.403). From the repository root:

```sh
dotnet restore services/backend/SurveyPlatform.sln
dotnet tool restore
dotnet build services/backend/SurveyPlatform.sln --no-restore
```

For a local database, copy `.env.example` to `.env`, replace the password placeholder, and run `docker compose up -d --wait postgres`. Compose reads `.env`; the API and EF tools do not load it automatically.

Set the connection string in the shell before running the API or EF commands. For PowerShell (replace the password with your local value):

```powershell
$env:ConnectionStrings__SurveyPlatform = 'Host=localhost;Port=5432;Database=survey_platform;Username=survey_platform;Password=<your-local-password>'
dotnet ef database update --project services/backend/src/SurveyPlatform.Infrastructure --startup-project services/backend/src/SurveyPlatform.Api
dotnet run --project services/backend/src/SurveyPlatform.Api --launch-profile http
```

Use the same database name, user, port, and password configured in `.env`. Never commit actual connection strings. The API requires this configuration and does not apply migrations automatically. The initial migration creates only EF's migration-history table; abstract base classes are not registered as entities.

Create future migrations with:

```sh
dotnet ef migrations add <MigrationName> --project services/backend/src/SurveyPlatform.Infrastructure --startup-project services/backend/src/SurveyPlatform.Api --output-dir Persistence/Migrations
```

Run `docker compose down` to stop the local database while retaining its volume.

### Tests

- `services/backend/tests/SurveyPlatform.UnitTests`: isolated Domain and Application tests; currently empty. Run with `dotnet test services/backend/tests/SurveyPlatform.UnitTests`.
- `services/backend/tests/SurveyPlatform.IntegrationTests`: PostgreSQL migration and persistence tests. Run with `dotnet test services/backend/tests/SurveyPlatform.IntegrationTests` after configuring the test connection below.

Create the ignored local file `services/backend/tests/SurveyPlatform.IntegrationTests/appsettings.Test.json` with the following structure and your local connection details. It is copied to the test output directory:

```json
{
  "ConnectionStrings": {
    "SurveyPlatform": "Host=localhost;Port=5432;Database=postgres;Username=survey_platform;Password=<your-local-password>"
  }
}
```

Set `SURVEY_TEST_POSTGRES` to override the complete connection string. The JSON file is required even when using the override. The root `.env` file is not loaded by the tests. Use a dedicated local PostgreSQL test server whose test role can create databases. Tests create randomly named `survey_test_*` databases and delete only those databases afterward. They verify the empty migration and synchronous/asynchronous auditing with a test-only entity; no test entities enter the application model.

The HTTP launch profile listens at `http://localhost:5077`. With no endpoints mapped, requests return HTTP 404. Stop the host with Ctrl+C.

## Dependencies

- .NET 10 and the ASP.NET Core shared framework, targeting `net10.0`.
- EF Core 10.0.13 and Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3 for PostgreSQL persistence.
- Microsoft.EntityFrameworkCore.Design and the repository-local `dotnet-ef` tool, both 10.0.13, for migrations.
- PostgreSQL 18; Docker Compose is the provided local development option. A database is needed for migration application and persistence, but not for compilation.
- Angular applications are planned and are not required for the backend.
- Backend integration tests use xUnit, Microsoft.NET.Test.Sdk, and the Visual Studio test runner, with Coverlet available for coverage collection.
