# survey-platform

## Project Overview

Survey and feedback platform built with ASP.NET Core, PostgreSQL, Angular, and TypeScript. In development, with planned support for versioned surveys, Arabic and English forms, scheduled notifications, NPS dashboards, and AI comment analysis.

## Features

The backend currently contains an empty ASP.NET Core host and three class libraries:

- `SurveyPlatform.Api`: HTTP host and composition root; references Application and Infrastructure.
- `SurveyPlatform.Application`: use cases and interfaces; references Domain.
- `SurveyPlatform.Domain`: domain models and business rules; no project dependencies.
- `SurveyPlatform.Infrastructure`: persistence and integration implementations; references Application.

No endpoints, business features, database integration, or Angular applications are implemented yet.

## Setup

Install the .NET 10 SDK (created and verified with SDK 10.0.403). From the repository root:

```sh
dotnet restore services/backend/SurveyPlatform.sln
dotnet build services/backend/SurveyPlatform.sln --no-restore
dotnet run --project services/backend/src/SurveyPlatform.Api --launch-profile http
```

The HTTP launch profile listens at `http://localhost:5077`. With no endpoints mapped, requests return HTTP 404. Stop the host with Ctrl+C.

## Dependencies

- .NET 10 and the ASP.NET Core shared framework, targeting `net10.0`.
- No third-party NuGet packages are currently required.
- PostgreSQL and Angular are planned components and are not required to build the current backend scaffold.
