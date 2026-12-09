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