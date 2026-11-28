# survey-platform

## Project Overview

Survey and feedback platform built with ASP.NET Core, PostgreSQL, Angular, and TypeScript, plus a Python service for AI comment analysis. In development, with planned support for versioned surveys, Arabic and English forms, scheduled notifications, NPS dashboards, and AI comment analysis.

## Features

The backend currently contains an empty ASP.NET Core host and three class libraries:

- `SurveyPlatform.Api`: HTTP host and composition root; references Application and Infrastructure.
- `SurveyPlatform.Application`: use cases and interfaces; references Domain.
- `SurveyPlatform.Domain`: domain models and business rules; no project dependencies.
- `SurveyPlatform.Infrastructure`: persistence and integration implementations; references Application.

The persistence foundation includes a PostgreSQL DbContext, UUIDv7 entity identifiers, automatic UTC creation/update auditing, an empty initial migration, and a subsequent survey-definition migration. Audit actor identifiers are nullable for anonymous and system operations; authenticated request identities will be used once authentication is configured.

### Survey definitions and invitation settings

- Surveys contain numbered versions, ordered sections, questions, and choice options. Text, single-choice, multiple-choice, rating, and NPS question types are supported by the domain model. Rating defaults to 1–5; NPS is fixed at 0–10.
- Separate translation entities hold Arabic (`ar`) and English (`en`) content. Each parent permits one translation per language. Publication validates all content for the version's selected languages and locks the definition against domain edits. A new version starts as an empty draft; automatic cloning is not implemented.
- Answer-based navigation supports single-choice option jumps and inclusive NPS/rating score ranges. Questions can continue in order, jump forward, or end the survey. Positions remain unique within each section. Publication validates destinations and rejects overlapping ranges.
- Each survey owns invitation settings stored in its `Surveys` row, with no independent ID or audit fields. Settings-only changes update the survey's audit fields. Email is the default channel, WhatsApp is optional, and both can be selected independently. The default interval is 60 minutes and the time zone is UTC. Automatic invitations are disabled until explicitly enabled on an active survey with a published version. Archiving disables them.
- These are domain entities and database mappings only. Admin endpoints, UI, scheduling execution, arrival fetching, invitation delivery, and authentication are not implemented yet.

Example domain usage (not an HTTP endpoint):

```csharp
var survey = new Survey("arrival-feedback", "Arrival feedback");
var version = survey.AddVersion(1);
version.AddTranslation("en", "Tell us about your experience");
var section = version.AddSection(1);
section.AddTranslation("en", "Your journey");
var question = section.AddQuestion("recommend", QuestionType.Nps, 1, isRequired: true);
question.AddTranslation("en", "How likely are you to recommend us?");
version.Publish(TimeProvider.System.GetUtcNow());
survey.Activate();
survey.InvitationSettings.Configure(
    InvitationChannel.Email | InvitationChannel.WhatsApp, 60, "Africa/Cairo");
survey.InvitationSettings.Enable();
dbContext.Surveys.Add(survey);
await dbContext.SaveChangesAsync();
```

The example uses `SurveyPlatform.Domain.Surveys` and the infrastructure DbContext. Load the complete survey/version graph, including sections, questions, options, score routes, translations, and settings, before modifying definitions, publishing, or resolving navigation. See [survey definition decisions](docs/architecture/survey-definitions.md).

Configure branches on a draft after creating the target questions in the same version:

```csharp
mealsOption.SetNextQuestion(mealsQuestion);
crewOption.SetNextQuestion(crewQuestion);
serviceQuestion.SetDefaultNextQuestion(commentsQuestion);
mealsQuestion.SetDefaultNextQuestion(commentsQuestion);
crewQuestion.SetDefaultNextQuestion(commentsQuestion);
commentsQuestion.EndSurveyByDefault();

npsQuestion.AddScoreRoute(0, 6, improvementQuestion);
npsQuestion.AddScoreEndRoute(9, 10);

var next = version.GetNextQuestion(serviceQuestion.Id, selectedOptionId: mealsOption.Id);
```

The names above represent questions and options created earlier. Jumps must move forward by section position, then question position. An option without an override inherits its question's default; unmatched numeric scores also use that default. `GetNextQuestion` returns null for an explicit end or the final ordered question. Multiple-choice option routing is deferred. These domain methods are available for later API/renderer use; respondent navigation UI and submission validation endpoints are not implemented yet.

### Comment analysis service

`services/analysis/` is a Python package, `comment_analysis`, that will classify free-text survey comments against a versioned guest-experience taxonomy. It currently contains only the taxonomy and its domain model:

- `taxonomy/gx-categories.v1.yaml` defines 14 categories, each with a stable `UPPER_SNAKE_CASE` code, a name, and a description. Codes are stored with future labels, so never rename or reuse one. Names and descriptions can be refined, but they will become part of the classification prompt, so a wording change affects results and needs re-evaluation.
- `src/comment_analysis/domain/` holds `Category`, `Taxonomy`, `Sentiment`, `CommentLabel`, and `ClassificationResult`. A comment receives at most one label per category, each with a sentiment (positive, negative, or neutral), a confidence between 0 and 1, and a short reason. A comment that matches no category has an empty result. The package depends only on the Python standard library.
- Taxonomy loading, prompt building, PII redaction, the model client, persistence, and the command-line entry point are not implemented yet. The service does not call any model API and is not connected to the backend or the database.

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

### Comment analysis service setup

Install Python 3.12 or newer and [uv](https://docs.astral.sh/uv/). From `services/analysis`:

```sh
uv sync
uv run ruff check src
uv run ruff format --check src
uv run mypy
```

The service has no runtime dependencies, tests, database, or API credentials yet. `uv sync` creates `uv.lock` on first use; commit it when it appears.

### Tests

- `services/backend/tests/SurveyPlatform.UnitTests`: domain tests for publication, translations, validation, invitation settings, and answer-based navigation. Run with `dotnet test services/backend/tests/SurveyPlatform.UnitTests`.
- `services/backend/tests/SurveyPlatform.IntegrationTests`: PostgreSQL migration and persistence tests. Run with `dotnet test services/backend/tests/SurveyPlatform.IntegrationTests` after configuring the test connection below.

Create the ignored local file `services/backend/tests/SurveyPlatform.IntegrationTests/appsettings.Test.json` with the following structure and your local connection details. It is copied to the test output directory:

```json
{
  "ConnectionStrings": {
    "SurveyPlatform": "Host=localhost;Port=5432;Database=postgres;Username=survey_platform;Password=<your-local-password>"
  }
}
```

Set `SURVEY_TEST_POSTGRES` to override the complete connection string. The JSON file is required even when using the override. The root `.env` file is not loaded by the tests. Use a dedicated local PostgreSQL test server whose test role can create databases. Tests create randomly named `survey_test_*` databases and delete only those databases afterward. They verify the empty baseline, subsequent migrations, survey graph persistence and constraints, and synchronous/asynchronous auditing with a test-only entity; no test entities enter the application model.

The HTTP launch profile listens at `http://localhost:5077`. With no endpoints mapped, requests return HTTP 404. Stop the host with Ctrl+C.

## Dependencies

- .NET 10 and the ASP.NET Core shared framework, targeting `net10.0`.
- EF Core 10.0.13 and Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3 for PostgreSQL persistence.
- Microsoft.EntityFrameworkCore.Design and the repository-local `dotnet-ef` tool, both 10.0.13, for migrations.
- PostgreSQL 18; Docker Compose is the provided local development option. A database is needed for migration application and persistence, but not for compilation.
- Angular applications are planned and are not required for the backend.
- Python 3.12 or newer and uv for the analysis service, which has no runtime dependencies yet. Ruff, mypy, and pytest are the development tools configured in `services/analysis/pyproject.toml`; pytest has no tests to run yet.
- Backend integration tests use xUnit, Microsoft.NET.Test.Sdk, and the Visual Studio test runner, with Coverlet available for coverage collection.
