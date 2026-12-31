# Advanced Banking System (ABS)

[![ABS Core Banking CI](https://github.com/toblerdev/advanced-banking-system/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/toblerdev/advanced-banking-system/actions/workflows/ci.yml)

**A ToblerIQ banking technology project.**

## Overview

Advanced Banking System (ABS) is a modern, modular core banking platform designed to provide secure, efficient, and scalable banking services.

The platform is being developed with an emphasis on maintainability, automated testing, data security, and operational efficiency.

## Technology Stack

- C#
- .NET 10
- ASP.NET Core
- PostgreSQL 18
- OpenAPI
- xUnit
- GitHub Actions

## Architecture

ABS follows a modular, layered architecture with clearly defined responsibilities.

| Project | Responsibility |
|---|---|
| ABS.Api | REST API and HTTP endpoints |
| ABS.Application | Application services and interfaces |
| ABS.Domain | Banking entities and business rules |
| ABS.Infrastructure | Data access and infrastructure implementations |
| ABS.UnitTests | Automated unit testing |
| ABS.IntegrationTests | API integration testing |

## Development Environment

ABS uses PostgreSQL 18 for local database development.

The database environment includes a dedicated PostgreSQL
instance, restricted application credentials, and UTC
server configuration.

For installation, configuration, and security verification,
see the [PostgreSQL Development Setup Guide](docs/development/postgresql-setup.md).

## Intelligent Branch Workstation

The React and TypeScript frontend lives in `src/ABS.Web`. It builds
separately from `ABS.slnx`. Use Node.js 24 and npm to match CI.
From the repository root, run

```bash
cd src/ABS.Web
npm ci --ignore-scripts
npm run dev
```

Open the local URL printed by Vite. In another terminal, from the repository
root, run `dotnet run --project src/ABS.Api --launch-profile http`.
Vite forwards public preview requests to the local API on port 5205.
Use only the [isolated synthetic preview](docs/development/preview-access.md).
Search and detail require configured PostgreSQL and published demo records.
Each visible account also needs [explicit publication](docs/development/preview-inquiry-contracts.md).
Never put database credentials in the frontend. Stop both servers with Ctrl+C.

Run `npm run build` in the same directory to type-check the project
and generate `dist/`. Use `npm run preview` to inspect that build locally.
For a deployed build, route `/api/preview/` to ASP.NET Core on the same
origin. The Vite development proxy is not part of the production build.
Run `npm test` with Google Chrome installed to exercise the read-only UI
against intercepted synthetic responses, without a database.

## Build and Test

```bash
dotnet restore ABS.slnx
dotnet build ABS.slnx
dotnet test ABS.slnx
```

## Continuous Integration

GitHub Actions automatically builds and tests the solution.

The main branch is protected by repository rules requiring pull requests and successful automated status checks before merging.

## Development Roadmap

- Core Banking API
- PostgreSQL database persistence
- Customer and account relationship management
- Banking transaction processing
- Intelligent Branch Workstation
- AI-assisted banking services
- Google Cloud deployment

## Project Status

ABS is currently under active development.
