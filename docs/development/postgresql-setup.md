
# PostgreSQL Development Environment

**Advanced Banking System (ABS) — ToblerIQ**

## 1. Overview

PostgreSQL is the selected relational database platform for ABS.

The local database environment was established under ABS-22.

EF Core and PostgreSQL connectivity were established under ABS-23.

Permanent database context implementation and entity mappings
will be introduced under ABS-24.

The local development environment is designed to provide:

- Independent database infrastructure.
- Reproducible development configuration.
- Restricted application database permissions.
- Secure credential management.
- Consistent UTC timestamp handling.
- Compatibility with future EF Core persistence implementations.

This document describes the macOS development environment
established under ABS-22 and the application database
connectivity configuration established under ABS-23.


## 2. Development Configuration

| Parameter | Value |
|---|---|
| Database platform | PostgreSQL |
| Major version | 18 |
| Verified version | 18.7 |
| Installation method | Homebrew |
| Host | localhost |
| Port | 5433 |
| Database | abs_dev |
| Application role | abs_app |
| Encoding | UTF-8 |
| Timezone | UTC |
| Password authentication | SCRAM-SHA-256 |

Port 5433 allows ABS to operate independently of existing
PostgreSQL installations using the default port 5432.


## 3. PostgreSQL Installation

Install PostgreSQL 18 using Homebrew:

```bash
HOMEBREW_NO_INSTALL_CLEANUP=1 brew install postgresql@18
```

Define the PostgreSQL executable and data directory locations:

```bash
PG18_BIN="$(brew --prefix postgresql@18)/bin"
PG18_DATA="$(brew --prefix)/var/postgresql@18"
```

Verify the installation:

```bash
"$PG18_BIN/psql" --version
cat "$PG18_DATA/PG_VERSION"
```

Homebrew normally initializes the database cluster during
installation.

Do not start the service until the server port and
authentication configuration have been reviewed.


## 4. Server Configuration

Back up the original configuration files before modifying them.

```bash
cp -pn "$PG18_DATA/postgresql.conf" \
  "$PG18_DATA/postgresql.conf.original"

cp -pn "$PG18_DATA/pg_hba.conf" \
  "$PG18_DATA/pg_hba.conf.original"
```

Preserve existing backups if these commands have already
been executed.

Edit the PostgreSQL configuration:

```bash
nano "$PG18_DATA/postgresql.conf"
```

Ensure the following settings are active and not commented out:

```ini
listen_addresses = 'localhost'
port = 5433
password_encryption = scram-sha-256
timezone = 'UTC'
```

These settings restrict TCP access to the local machine,
avoid conflicts with existing PostgreSQL services, configure
secure password verifiers and establish UTC as the default
server timezone.


## 5. Client Authentication

Edit the authentication configuration:

```bash
nano "$PG18_DATA/pg_hba.conf"
```

For the dedicated local ABS cluster, replace the default
active authentication rules with:

```text
# ABS local development authentication

# Local database administration
local   all          ADMIN_USERNAME             peer

# ABS application connections
host    abs_dev      abs_app    127.0.0.1/32     scram-sha-256
host    abs_dev      abs_app    ::1/128          scram-sha-256

# Reject all other database connections
local   all          all                        reject
host    all          all        0.0.0.0/0       reject
host    all          all        ::/0            reject

# Reject physical replication connections
local   replication  all                        reject
host    replication  all        0.0.0.0/0       reject
host    replication  all        ::/0            reject
```

Replace ADMIN_USERNAME with the authorized local operating
system username corresponding to the PostgreSQL administrator
role.

The authentication configuration implements a default-deny
policy:

- Administrative connections are permitted through the local
  Unix socket using peer authentication.
- Application connections are permitted exclusively to abs_dev
  using the abs_app role.
- IPv4 and IPv6 loopback application connections require
  SCRAM-SHA-256 password authentication.
- Application connections to other databases are rejected.
- Application connections through Unix sockets are rejected.
- Administrative TCP connections are rejected.
- Physical replication connections are rejected.

PostgreSQL evaluates authentication rules sequentially and
applies the first matching rule. Rule ordering must therefore
be preserved.

Trust authentication must not be enabled.

SCRAM-SHA-256 protects password authentication but does not
itself provide encryption of database traffic. Production
deployments require additional transport security controls.

For an already running PostgreSQL instance, validate the
authentication rules using pg_hba_file_rules before reloading
the configuration.

```sql
SELECT COUNT(*) AS configuration_errors
FROM pg_hba_file_rules
WHERE error IS NOT NULL;
```

The expected result is zero configuration errors.

Reload the configuration:

```sql
SELECT pg_reload_conf();
```

Keep the existing administrative session open until new
administrative and application connections have been
successfully verified.

A successful reload signal does not independently establish
that the revised rules are being enforced. Verify enforcement
through new connection attempts.


## 6. Start and Verify PostgreSQL

Confirm that port 5433 is available before starting the
service.

```bash
lsof -nP -iTCP:5433 -sTCP:LISTEN
```

Validate the effective server configuration:

```bash
for setting in port listen_addresses timezone password_encryption
do
  echo "$setting:"

  LC_ALL=en_US.UTF-8 "$PG18_BIN/postgres" \
    -D "$PG18_DATA" -C "$setting"
done
```

Start PostgreSQL:

```bash
brew services start postgresql@18
```

Verify service availability:

```bash
brew services list

"$PG18_BIN/pg_isready" -h localhost -p 5433
```

Connect through the local Unix socket:

```bash
"$PG18_BIN/psql" -h /tmp -p 5433 -d postgres
```

The local operating system username must correspond to an
authorized PostgreSQL administrator role.

Verify the running server configuration:

```sql
SELECT name, setting
FROM pg_settings
WHERE name IN (
    'port',
    'listen_addresses',
    'TimeZone',
    'password_encryption',
    'data_directory'
)
ORDER BY name;
```

Review authentication rules:

```sql
SELECT line_number, type, database, user_name,
       address, auth_method, error
FROM pg_hba_file_rules
ORDER BY line_number;
```

Confirm that no authentication parsing errors or trust rules
remain.


## 7. Database Security Model

The local development environment uses three database roles.

| Role | Responsibility |
|---|---|
| Local administrator | Database administration and role provisioning |
| abs_migrator | Database migrations, schema ownership and management |
| abs_app | Restricted application data access |

The application role must not have administrative privileges
or permission to modify database schemas.

The dedicated migration role was introduced under ABS-26.

See `docs/development/abs-26-migration-deployment.md`
for migration deployment and runtime permission details.


## 8. Create the Application Role

Connect as the local database administrator.

```sql
CREATE ROLE abs_app
    WITH LOGIN
    NOSUPERUSER
    NOCREATEDB
    NOCREATEROLE
    NOREPLICATION
    NOBYPASSRLS;
```

Assign a strong, unique password using the interactive
PostgreSQL command:

```text
\password abs_app
```

Never include passwords in SQL scripts, repository files
or documentation.


## 9. Create the Development Database

Execute as the local administrator:

```sql
CREATE DATABASE abs_dev
    WITH OWNER = CURRENT_USER
    ENCODING = 'UTF8'
    TEMPLATE = template0;
```

Restrict default database privileges:

```sql
REVOKE ALL ON DATABASE abs_dev FROM PUBLIC;

GRANT CONNECT ON DATABASE abs_dev TO abs_app;
```

Connect to the new database:

```text
\c abs_dev
```

Configure schema permissions:

```sql
REVOKE ALL ON SCHEMA public FROM PUBLIC;

GRANT USAGE ON SCHEMA public TO abs_app;
```

Application permissions on individual tables and sequences
will be granted as required during persistence implementation.


## 10. Application Connection Parameters

| Parameter | Value |
|---|---|
| Host | 127.0.0.1 |
| Port | 5433 |
| Database | abs_dev |
| Username | abs_app |
| Password | Stored outside the repository |

Test the application connection:

```bash
"$PG18_BIN/psql" \
  -h 127.0.0.1 \
  -p 5433 \
  -U abs_app \
  -d abs_dev \
  -W
```

The application must not use database administrator
credentials.


## 11. Security Verification

The following scenarios were verified during ABS-22
implementation.

| Scenario | Expected Result |
|---|---|
| Correct application password | Accepted |
| Incorrect application password | Rejected |
| Application database connection | Allowed |
| Administrator Unix socket connection | Allowed |
| Administrator TCP connection | Denied |
| Application IPv4 connection to abs_dev | Allowed |
| Application IPv6 connection to abs_dev | Allowed |
| Application IPv4 connection to postgres | Denied |
| Application IPv4 connection to template1 | Denied |
| Application IPv6 connection to postgres | Denied |
| Application Unix socket connection | Denied |
| Schema usage | Allowed |
| Table creation | Denied |
| Schema creation | Denied |
| Temporary table creation | Denied |
| Administrator role assumption | Denied |
| Table access without explicit grants | Denied |
| Explicitly granted SELECT | Allowed |
| Explicitly granted INSERT | Allowed |
| Explicitly granted UPDATE | Allowed |
| DELETE without a grant | Denied |
| TRUNCATE without a grant | Denied |
| ALTER TABLE by application role | Denied |
| DROP TABLE by application role | Denied |

Table-level permissions were verified using a disposable
test table, which was removed after testing.

No permanent banking tables were created as part of ABS-22.


## 12. Credential Management

Database credentials must remain outside source control.

ABS uses .NET User Secrets for local development database
credentials.

The UserSecretsId is maintained in the ABS.Api project file.
This identifier may be committed to source control because
it does not contain authentication credentials.

The database connection configuration key is:

```text
ConnectionStrings:AbsDatabase
```

.NET User Secrets stores development credentials outside
the repository. User Secrets does not encrypt stored values
and must not be used as a production secret management system.

Environment variable configuration is supported through
the standard ASP.NET Core configuration system.

Production deployments require an approved secret management
system, credential rotation and restricted secret access.

Database credentials must never be included in:

- Source code.
- Committed application configuration files.
- SQL scripts.
- Documentation.
- Application logs.
- GitHub Actions workflow definitions.
- Public demonstration data.

Only synthetic customer and banking data may be used in
the public demonstration environment.


## 13. Troubleshooting

### Port Conflict

Verify which process is listening on port 5433:

```bash
lsof -nP -iTCP:5433 -sTCP:LISTEN
```

Confirm that the PostgreSQL 18 port setting is active and
not commented out.

### Service Availability

```bash
brew services list

"$PG18_BIN/pg_isready" -h localhost -p 5433
```

### Authentication Failure

Verify the database username, password, connection port
and applicable authentication rules.

Do not enable trust authentication to bypass authentication
problems.

### Missing Application Connection Configuration

Confirm that the ABS.Api project contains a UserSecretsId.

Confirm that the local User Secrets configuration contains
the ConnectionStrings:AbsDatabase key.

If necessary, reconfigure the connection using the
interactive credential configuration procedure in Section 17.

Do not print or share the complete connection string.

### Unexpected Database Target

Confirm that the configured connection uses:

- Host: 127.0.0.1
- Port: 5433
- Database: abs_dev
- Username: abs_app

Do not bypass the target validation implemented in
ABS.DatabaseCheck.

### Locale Diagnostics

When invoking the PostgreSQL server executable manually,
specify a valid installed locale if required:

```bash
LC_ALL=en_US.UTF-8 "$PG18_BIN/postgres" \
  -D "$PG18_DATA" -C port
```

### Existing PostgreSQL Installations

Do not modify, migrate or remove unrelated PostgreSQL
clusters when configuring ABS.

Use explicit executable paths and port numbers to avoid
connecting to the wrong database server.


## 14. Production Considerations

This configuration is intended exclusively for local
development.

Institutional and cloud deployments require additional
security controls, including:

- Separate administrative, migration and runtime roles.
- Managed credential storage and rotation.
- Encrypted network connections.
- Database server certificate and identity validation.
- Network access restrictions.
- Database auditing and monitoring.
- Backup and recovery procedures.
- Database availability and disaster recovery planning.
- Security patch management.
- Table-specific and operation-specific access policies.

Production database connections should use authenticated
encrypted transport with appropriate certificate validation.

For PostgreSQL connections, SSL Mode=VerifyFull should
be evaluated as the production configuration standard.

Production security requirements will be addressed during
deployment architecture and security hardening.


## 15. Related Work

- ABS-22 — Create PostgreSQL development database.
- ABS-23 — Configure EF Core and PostgreSQL provider.
- ABS-24 — Implement DbContext and entity mappings.
- ABS-20 — Database Persistence.
- ABS-100 — Customer and account relationship data model.
- ABS-130 — Configure PostgreSQL integration testing in
  GitHub Actions.


## 16. EF Core and PostgreSQL Provider

### 16.1 Technology Configuration

The following technology versions were verified during
ABS-23 implementation.

| Component | Verified Version |
|---|---|
| Target framework | .NET 10 |
| PostgreSQL | 18.7 |
| Entity Framework Core | 10.0.15 |
| EF Core Relational | 10.0.15 |
| Npgsql EF Core Provider | 10.0.4 |
| Npgsql | 10.0.4 |

The PostgreSQL EF Core provider is explicitly versioned
in ABS.Infrastructure.csproj.

```bash
dotnet add src/ABS.Infrastructure/ABS.Infrastructure.csproj \
  package Npgsql.EntityFrameworkCore.PostgreSQL \
  --version 10.0.4
```

This command is provided for reference. It is not required
when restoring an existing ABS repository.

Restore existing project dependencies using:

```bash
dotnet restore ABS.slnx
```

### 16.2 Architectural Boundaries

Database provider dependencies are maintained within
the Infrastructure layer.

ABS.Domain and ABS.Application must remain independent
of Entity Framework Core and Npgsql.

Database connectivity configuration must remain separate
from banking business logic.

The permanent banking database context and entity
mappings will be implemented under ABS-24.

### 16.3 Project Responsibilities

| Project | Responsibility |
|---|---|
| ABS.Api | Application hosting and configuration |
| ABS.Application | Application services and repository interfaces |
| ABS.Domain | Banking domain entities and business rules |
| ABS.Infrastructure | Persistence implementations and database providers |
| ABS.DatabaseCheck | Local database connectivity verification |
| ABS.UnitTests | Automated unit testing |
| ABS.IntegrationTests | Automated API integration testing |

The ABS.DatabaseCheck utility references ABS.Infrastructure
to access the configured database provider dependencies.

The verification utility also references the
Microsoft.AspNetCore.App shared framework to support
configuration and User Secrets retrieval.

No database provider dependencies are introduced into
the Domain or Application projects.


## 17. Application Connection Configuration

### 17.1 Configuration Key

ABS uses the following connection configuration key:

```text
ConnectionStrings:AbsDatabase
```

The corresponding ASP.NET Core environment variable is:

```text
ConnectionStrings__AbsDatabase
```

The standard ASP.NET Core configuration system supports
environment variable overrides.

The local ABS.DatabaseCheck utility intentionally reads
User Secrets directly rather than environment variables.

The operational banking API does not yet establish
database connections.

### 17.2 Local Connection Settings

| Parameter | Value |
|---|---|
| Host | 127.0.0.1 |
| Port | 5433 |
| Database | abs_dev |
| Username | abs_app |
| Password | Local User Secrets |
| SSL Mode | Prefer |
| Connection Timeout | 5 seconds |
| Command Timeout | 30 seconds |
| Connection Pooling | Enabled |
| Include Error Detail | False |
| Log Parameters | False |
| Application Name | ABS.Api |

SSL Mode=Prefer is permitted for the isolated local
development environment.

This setting does not guarantee encrypted transport
or server identity verification.

Production deployments must use authenticated encrypted
transport with appropriate certificate validation.

### 17.3 Initialize Local User Secrets

The ABS.Api project already contains a UserSecretsId.

For an existing repository, retain the committed
identifier.

If initializing a new project without an identifier,
use:

```bash
dotnet user-secrets init \
  --project src/ABS.Api/ABS.Api.csproj
```

The UserSecretsId identifies the local configuration
storage location and is not an authentication credential.

### 17.4 Configure the Local Database Connection

Run the following command from the repository root.

The password is requested interactively without displaying
it or placing it in the shell command history.

```bash
python3 - <<'PY'
import getpass
import json
import subprocess

password = getpass.getpass(
    "ABS database password: "
)

if not password:
    raise SystemExit("Password must not be empty.")

escaped_password = password.replace('"', '""')

connection_string = (
    "Host=127.0.0.1;"
    "Port=5433;"
    "Database=abs_dev;"
    "Username=abs_app;"
    f'Password="{escaped_password}";'
    "SSL Mode=Prefer;"
    "Timeout=5;"
    "Command Timeout=30;"
    "Pooling=true;"
    "Include Error Detail=false;"
    "Log Parameters=false;"
    "Application Name=ABS.Api;"
)

payload = json.dumps({
    "ConnectionStrings:AbsDatabase": connection_string
})

subprocess.run(
    [
        "dotnet",
        "user-secrets",
        "set",
        "--project",
        "src/ABS.Api/ABS.Api.csproj"
    ],
    input=payload,
    text=True,
    check=True
)
PY
```

Do not display or share the contents of the local
User Secrets file.

User Secrets is intended only for local development
and stores credentials without encryption.

### 17.5 Configuration Security Requirements

Connection strings must not be included in committed
application configuration files when they contain
authentication credentials.

Database passwords must not be passed as command-line
arguments or included in shell scripts.

Connection strings and authentication credentials must
not be written to application logs.

Database error handling must avoid exposing sensitive
connection information.

Production secret management will be implemented
separately from banking business logic.


## 18. Database Connectivity Verification

### 18.1 Verification Utility

ABS includes a dedicated development utility:

```text
tools/
└── ABS.DatabaseCheck/
    ├── ABS.DatabaseCheck.csproj
    └── Program.cs
```

The utility is included in ABS.slnx and references
ABS.Infrastructure.

The utility retrieves the existing ABS.Api UserSecretsId
and loads the database connection configuration.

No separate credential storage is required.

The utility is independent of the operational banking API.

### 18.2 Verification Design

The utility performs the following operations:

1. Locate the ABS.Api project file.
2. Retrieve the User Secrets identifier.
3. Load the database connection configuration.
4. Validate the connection string.
5. Validate the expected database target.
6. Establish an authenticated Npgsql connection.
7. Verify the connected database, role and server port.
8. Execute a read-only SQL query.
9. Verify Entity Framework Core connectivity.
10. Verify invalid password rejection.
11. Verify missing configuration rejection.
12. Verify unexpected database target rejection.

The expected database target is defined using constants
within the verification utility.

The utility must reject unexpected database targets
before attempting a database connection.

The utility does not print passwords or complete
connection strings.

### 18.3 Execute Verification

Ensure the local PostgreSQL 18 service is running.

From the repository root, execute:

```bash
dotnet build tools/ABS.DatabaseCheck/ABS.DatabaseCheck.csproj \
  --configuration Release
```

Then execute:

```bash
dotnet run \
  --project tools/ABS.DatabaseCheck/ABS.DatabaseCheck.csproj \
  --configuration Release \
  --no-build
```

### 18.4 Verification Scenarios

| ID | Scenario | Expected Result |
|---|---|---|
| DB-01 | Connection configuration retrieval | Accepted |
| DB-02 | Connection string parsing | Accepted |
| DB-03 | Expected database target | Accepted |
| DB-04 | Npgsql authenticated connection | Successful |
| DB-05 | Connected database identity | abs_dev |
| DB-06 | Authenticated application role | abs_app |
| DB-07 | Actual server port | 5433 |
| DB-08 | Read-only SQL execution | Successful |
| DB-09 | EF Core connectivity | Successful |
| DB-10 | Invalid password | Rejected |
| DB-11 | Missing configuration | Rejected |
| DB-12 | Unexpected database target | Rejected |

DB-10 requires PostgreSQL to return SQLSTATE 28P01,
indicating invalid password authentication.

Connection pooling is disabled for the invalid password
test to require a new physical connection.

An intentional authentication failure may appear in the
PostgreSQL server logs.

DB-11 verifies rejection of:

- Null connection configuration.
- Empty connection configuration.
- Whitespace-only connection configuration.

DB-12 verifies rejection of:

- Unexpected host.
- Unexpected port.
- Unexpected database.
- Unexpected application role.

DB-11 and DB-12 exercise the shared configuration
validation functions entirely in memory.

These scenarios verify the validation functions rather
than complete end-to-end application failure paths.

DB-12 does not attempt connections to unexpected hosts,
ports, databases or roles.

The existing PostgreSQL instance on port 5432 is not
accessed during these verification scenarios.

### 18.5 Expected Verification Results

```text
========================================
 ToblerIQ | ABS Database Check
========================================

[PASS] DB-01: Connection configuration found.
[PASS] DB-02: Connection string is valid.
[PASS] DB-03: Database target verified.

Host:     127.0.0.1
Port:     5433
Database: abs_dev
Username: abs_app

Starting PostgreSQL connectivity tests...

[PASS] DB-04: Npgsql connection successful.
[PASS] DB-05: Database: abs_dev
[PASS] DB-06: Role: abs_app
[PASS] DB-07: Server port: 5433
[PASS] DB-08: Read-only query successful.

Starting EF Core connectivity test...

[PASS] DB-09: EF Core connectivity successful.

Starting negative verification tests...

[PASS] DB-10: Invalid credentials rejected.
[PASS] DB-11: Missing configuration rejected.
[PASS] DB-12: Unexpected database targets rejected.

Database connectivity verification completed.
Results: 12 passed / 0 failed
```

The utility returns exit code 0 when all scenarios pass
and a nonzero exit code when verification fails.

### 18.6 ABS-23 Verification Baseline

The following results were established during
ABS-23 development.

| Verification | Result |
|---|---|
| Release solution build | Passed |
| Solution projects | 7 |
| Automated regression tests | 225 passed |
| Failed automated tests | 0 |
| Skipped automated tests | 0 |
| Database verification scenarios | 12 passed |
| Reported vulnerable NuGet packages | 0 |

The twelve database verification scenarios are separate
from the automated xUnit regression test suite.

The NuGet vulnerability results reflect the advisories
available at the time of verification.

### 18.7 Regression Testing

Build the complete solution:

```bash
dotnet build ABS.slnx \
  --configuration Release
```

Execute the automated regression tests:

```bash
dotnet test ABS.slnx \
  --configuration Release \
  --no-build
```

Verify direct and transitive package vulnerabilities:

```bash
dotnet list ABS.slnx package \
  --vulnerable \
  --include-transitive
```

The existing automated regression tests must remain
independent of the local PostgreSQL installation.

### 18.8 Continuous Integration

The database verification utility is included in
the solution for compilation.

The existing GitHub Actions solution build is expected
to compile the database verification utility without
requiring a running PostgreSQL instance.

Database connectivity verification is executed manually
against the local development database.

The verification utility must not be executed within
the existing CI workflow unless the required database
infrastructure and secure configuration are available.

PostgreSQL integration testing within GitHub Actions
will be addressed under ABS-130.


## 19. Persistence Implementation Boundaries

### 19.1 Current Implementation

ABS-23 establishes database connectivity and provider
configuration without introducing permanent banking
database tables.

The verification utility uses a verification-only
EF Core DbContext.

The verification-only DbContext does not contain
banking entity mappings.

The EF Core CanConnectAsync operation verifies
database connectivity but does not verify database
schema compatibility.

No database creation or migration operations are
performed by the verification utility.

### 19.2 Deferred Implementation

The following activities are outside the scope of ABS-23:

- Permanent banking DbContext implementation.
- Entity-to-table mappings.
- Database migrations.
- Permanent banking table creation.
- Replacement of the in-memory account repository.
- Transaction persistence.
- Production secret management.
- Production database transport security.
- PostgreSQL integration testing in GitHub Actions.

The permanent banking database context and entity
mappings will be introduced under ABS-24.

Subsequent persistence implementation must remain
consistent with the approved ABS-100 customer and
account relationship data model.

### 19.3 Existing Application Behavior

The existing banking API continues to operate using
the in-memory account repository.

Database connectivity is not required for the existing
API to start or execute its current operations.

Existing health endpoint behavior remains unchanged.

### 19.4 Database Administration

The restricted application role must not perform
database migrations or schema modifications.

Local database migrations use the dedicated
`abs_migrator` role, introduced under ABS-26.

The local administrator manages role provisioning.

Runtime application credentials must remain separate
from administrative and migration credentials.

See `docs/development/abs-26-migration-deployment.md`
for the approved migration deployment procedure.


### 19.5 Database Isolation

The existing PostgreSQL installation on port 5432
must remain independent of ABS.

ABS development connectivity uses PostgreSQL 18
on port 5433.

Unrelated PostgreSQL clusters must not be modified,
migrated or removed as part of ABS development.

---

**ToblerIQ — Advanced Banking System**

Development reference documentation.
