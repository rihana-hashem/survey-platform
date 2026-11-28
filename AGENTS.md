# Repository Guidelines

## Project Structure

The target layout uses ASP.NET Core, PostgreSQL, one Angular workspace containing two applications and shared libraries, and a Python analysis service. Paths below describe the intended structure; they may not exist yet.

```text
survey-platform/
├── frontend/
│   ├── angular.json
│   ├── package.json
│   ├── package-lock.json
│   ├── tsconfig.json
│   ├── projects/
│   │   ├── admin-web/
│   │   ├── survey-web/
│   │   ├── survey-renderer/
│   │   ├── ui/
│   │   └── api-client/
│   └── e2e/
├── services/
│   ├── backend/
│   │   ├── SurveyPlatform.sln
│   │   ├── src/
│   │   │   ├── SurveyPlatform.Api/
│   │   │   ├── SurveyPlatform.Application/
│   │   │   ├── SurveyPlatform.Domain/
│   │   │   └── SurveyPlatform.Infrastructure/
│   │   └── tests/
│   └── analysis/
│       ├── pyproject.toml
│       ├── taxonomy/
│       └── src/comment_analysis/
│           └── domain/
├── docs/
│   ├── architecture/
│   └── project-decisions.md
├── .github/
│   └── workflows/
├── AGENTS.md
├── compose.yaml
├── .env.example
└── README.md
```

- `admin-web` is the administration application; `survey-web` is the respondent application.
- `survey-renderer` contains shared survey rendering and form behavior. `ui` holds reusable presentation components. `api-client` holds shared API contracts and client access. Shared libraries must not depend on application code.
- `SurveyPlatform.Domain` holds business rules and domain models without infrastructure dependencies. `SurveyPlatform.Application` holds use cases and interfaces and depends on Domain. `SurveyPlatform.Infrastructure` implements persistence and external integrations. `SurveyPlatform.Api` exposes HTTP endpoints and configures dependency injection.
- Backend tests belong in `services/backend/tests/`; Python tests belong in `services/analysis/tests/`; frontend end-to-end tests belong in `frontend/e2e/`.
- Keep architecture documentation in `docs/architecture/` and architectural decisions in `docs/project-decisions.md`.
- `services/analysis/` is a Python service (package `comment_analysis`, sources under `src/`) that classifies survey comments against a versioned taxonomy kept in `services/analysis/taxonomy/`. Its `domain` package uses only the standard library: keep HTTP clients, database drivers, YAML parsing, and model SDKs out of it. A category `code` is a stable identifier stored with results, so never rename or reuse one. Category names and descriptions can be refined, but they shape classification behavior, so evaluate the effect of any wording change. Do not introduce dependencies between the analysis service and the .NET backend prematurely; document an integration in `docs/architecture/` before building it.

## Build and Run

Follow `README.md` for setup, pinned SDK and Node.js versions, configuration, and local service instructions. Do not present planned tooling as already available.

Once the corresponding projects exist:

- `dotnet restore services/backend/SurveyPlatform.sln` restores backend dependencies.
- `dotnet build services/backend/SurveyPlatform.sln` builds the backend.
- `dotnet run --project services/backend/src/SurveyPlatform.Api` starts the API.
- In `services/analysis/`, run `uv sync` to install the Python environment, then `uv run ruff check src`, `uv run ruff format --check src`, and `uv run mypy`.
- In `frontend/`, run `npm ci` to install locked dependencies. Use `npx ng serve admin-web` or `npx ng serve survey-web` to start an application.
- Use the root `compose.yaml` for local container services when available. Document service names and startup instructions in `README.md`.

## Coding Style

- Use four spaces and file-scoped namespaces in C#. Use PascalCase for types and public members, camelCase for local variables and parameters, and the `Async` suffix for asynchronous methods. Propagate cancellation tokens for request-driven I/O.
- Use four spaces and type hints in Python, following the `ruff` and strict `mypy` configuration in `services/analysis/pyproject.toml`. Use `snake_case` for modules, functions, and variables and PascalCase for classes. Model domain types as frozen dataclasses that validate their own invariants, and express state checks as named predicates such as `is_empty`.
- Use two spaces in TypeScript, HTML, and styles. Follow Angular naming conventions, enable strict typing, and avoid `any` without a specific reason.
- Organize application code by feature. Place reusable code in the appropriate library and avoid duplicating survey behavior across applications.
- Group EF Core entity configurations in feature folders under `Persistence/Configurations`. Give each configuration class its own file named after the class.
- Keep business rules in Domain or Application, persistence in Infrastructure, and HTTP concerns in Api. Validate inputs on the server even when frontend validation exists.
- Express business rules using domain language. Encapsulate state checks in named predicates such as `IsArchived`, `IsActive`, `IsDraft`, and `IsPublished`, rather than repeating enum comparisons throughout business methods. Keep the underlying comparison inside the predicate.
- Support Arabic right-to-left and English left-to-right layouts in bilingual features. Keep user-facing text localizable and controls and validation messages accessible.
- Follow repository formatter and analyzer configuration as it is introduced. Keep changes focused and preserve unrelated work.
- Keep this file current as important project conventions and rules are established during implementation. Record durable rules that guide future work; keep feature-specific details in architecture documentation and avoid turning temporary choices or unconfirmed suggestions into repository-wide requirements.

## Database and Configuration

- Use PostgreSQL for application persistence. Version schema changes with the backend and document migration commands when migration tooling is introduced.
- Never apply destructive migrations or reset shared databases without explicit authorization. Use isolated local or test databases for development checks.
- Keep secrets in environment variables or a local secret store. Commit only safe placeholders in `.env.example` and configuration examples.
- Use synthetic demo data and original branding. Do not commit credentials, private keys, tokens, personal data, database dumps, spreadsheets, or archives. Keep sensitive content out of logs and documentation.

## Testing

- Cover domain rules and application use cases with focused unit tests. Use PostgreSQL-backed integration tests for persistence behavior and API integration where appropriate.
- Run `dotnet test services/backend/SurveyPlatform.sln` once test projects exist. Integration tests must use a dedicated test database and must not depend on production services or data.
- Keep frontend unit tests near the code they exercise. Use `frontend/e2e/` for important application flows, including language direction and survey submission when implemented.
- Run relevant tests, configured lint checks, and affected application builds for code changes. Use repository-defined commands; do not assume scripts or test frameworks exist before they are configured.
- For documentation-only changes, review accuracy and run `git diff --check`. Report checks performed and checks that could not run.

## Commits and Pull Requests

Use short, imperative commit subjects, such as "Add survey response validation." Keep commits focused on one coherent change. Pull requests should describe the behavior change, relevant architectural or database implications, and verification performed. Link related issues when available and include screenshots for visible UI changes. Update setup and architecture documentation when behavior or tooling changes.
