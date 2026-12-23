# ABS-26 — EF Core Migration Deployment

## 1. Purpose

This document describes the controlled migration process for the Advanced Banking System (ABS).

The initial migration was applied to the local PostgreSQL development database only.

## 2. Local Database Configuration

| Setting | Value |
|---|---|
| PostgreSQL | Version 18 |
| Host | 127.0.0.1 |
| Port | 5433 |
| Database | abs_dev |
| Migration role | abs_migrator |
| Application role | abs_app |
| Initial migration | 20261223064925_InitialBankingSchema |

Local development uses `sslmode=disable` on the loopback connection. Cloud and production deployments require approved encrypted transport.

## 3. Database Security

The database uses three distinct roles:

- Local administrator: Database administration and role provisioning.
- abs_migrator: Schema creation, migration execution, and ownership.
- abs_app: Restricted application data access.

The application role has:

- SELECT on nine reference and configuration tables.
- SELECT, INSERT, UPDATE on five operational tables.
- INSERT only on audit.creation_audits.
- No DELETE permissions.
- No schema CREATE permissions.
- No access to EF Core migration history.

No blanket grants are made on future tables.

## 4. Migration Generation

The repository-local EF Core CLI is configured in `dotnet-tools.json`.

The design-time factory is located at:

`src/ABS.Infrastructure/Persistence/BankingDbContextFactory.cs`

The factory contains placeholder connection credentials and a separate design-time database name.

It is intended for migration generation, not deployment.

Do not use `dotnet ef database update` for ABS deployment.

The approved deployment workflow is:

1. Generate and review the EF Core migration.
2. Generate and inspect an idempotent SQL script.
3. Confirm the target database and migration role.
4. Obtain explicit deployment authorization.
5. Execute the reviewed SQL using `abs_migrator`.
6. Verify migration history, schema objects, and reference data.

## 5. Initial Migration

The initial migration is:

`20261223064925_InitialBankingSchema`

The reviewed SQL artifact is:

`artifacts/migrations/InitialBankingSchema.sql`

The `artifacts` directory is excluded from Git.

The SQL script already contains transaction statements. Do not combine it with `psql --single-transaction` without first reconciling transaction boundaries.

## 6. Deployment Command

After explicit authorization, execute the reviewed SQL from the repository root using the dedicated migration role:

    psql -X \
      "host=127.0.0.1 port=5433 dbname=abs_dev user=abs_migrator sslmode=disable" \
      -v ON_ERROR_STOP=1 \
      -f artifacts/migrations/InitialBankingSchema.sql

Never embed database passwords in source code, scripts, or command-line connection strings.

## 7. Initial Deployment Verification

The successful local deployment was verified to contain:

- Four banking schemas.
- Fifteen banking tables.
- Thirteen approved reference records.
- One EF Core migration-history entry.
- Primary keys, foreign keys, and other integrity constraints.
- No sequences in the four banking schemas.

Reference data:

| Table | Records |
|---|---:|
| account.account_statuses | 5 |
| account.account_types | 2 |
| customer.customer_statuses | 4 |
| customer.customer_types | 2 |
| Total | 13 |

Application-role authentication and reference-data read access were verified separately.

## 8. Recovery and Rollback

Stop deployment if PostgreSQL reports an error.

Inspect migration history and database state before attempting another deployment.

Do not drop schemas, delete migration-history records, or reverse migrations without an approved recovery plan.

Future environments require a verified backup and restoration procedure before schema deployment.

## 9. Application Integration

The banking schema is deployed locally.

The existing API has not yet been switched from its in-memory repository to PostgreSQL persistence.

That integration remains separate implementation work.
