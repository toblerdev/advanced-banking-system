# PostgreSQL Development Environment

**Advanced Banking System (ABS) — ToblerIQ**

## 1. Overview

PostgreSQL is the selected relational database platform for ABS.
The local database environment is established under ABS-22.
Application persistence integration will begin under ABS-23.

The local development environment is designed to provide:

- Independent database infrastructure.
- Reproducible development configuration.
- Restricted application database permissions.
- Secure credential management.
- Consistent UTC timestamp handling.
- Compatibility with future EF Core persistence implementations.

This document describes the macOS development environment established under ABS-22.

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
| Password encryption | SCRAM-SHA-256 |

Port 5433 allows ABS to operate independently of existing PostgreSQL installations using the default port 5432.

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

Homebrew normally initializes the database cluster during installation.

Do not start the service until the server port and authentication configuration have been reviewed.

## 4. Server Configuration

Back up the original configuration files before modifying them.

```bash
cp -pn "$PG18_DATA/postgresql.conf" \
  "$PG18_DATA/postgresql.conf.original"

cp -pn "$PG18_DATA/pg_hba.conf" \
  "$PG18_DATA/pg_hba.conf.original"
```

Preserve existing backups if these commands have already been executed.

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

These settings restrict TCP access to the local machine, avoid conflicts with existing PostgreSQL services, configure secure password verifiers and establish UTC as the default server timezone.

## 5. Client Authentication

Edit the authentication configuration:

```bash
nano "$PG18_DATA/pg_hba.conf"
```

For the dedicated local ABS cluster, replace the default active authentication rules with:

```text
# ABS local development authentication

# Local database administration
local   all          ADMIN_USERNAME             peer

# ABS application connections
host    abs_dev      abs_app    127.0.0.1/32      scram-sha-256
host    abs_dev      abs_app    ::1/128           scram-sha-256

# Reject all other database connections
local   all          all                         reject
host    all          all        0.0.0.0/0        reject
host    all          all        ::/0             reject

# Reject physical replication connections
local   replication  all                         reject
host    replication  all        0.0.0.0/0        reject
host    replication  all        ::/0             reject
```

Replace ADMIN_USERNAME with the authorized local operating system username corresponding to the PostgreSQL administrator role.

The authentication configuration implements a default-deny policy:

- Administrative connections are permitted through the local Unix socket using peer authentication.
- Application connections are permitted exclusively to abs_dev using the abs_app role.
- IPv4 and IPv6 loopback application connections require SCRAM-SHA-256 password authentication.
- Application connections to other databases are rejected.
- Application connections through Unix sockets are rejected.
- Administrative TCP connections are rejected.
- Physical replication connections are rejected.

PostgreSQL evaluates authentication rules sequentially and applies the first matching rule. Rule ordering must therefore be preserved.

Trust authentication must not be enabled.

SCRAM-SHA-256 protects password authentication but does not itself provide encryption of database traffic. Production deployments require additional transport security controls.

For an already running PostgreSQL instance, validate the authentication rules using pg_hba_file_rules before reloading the configuration.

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

Keep the existing administrative session open until new administrative and application connections have been successfully verified.

A successful reload signal does not independently establish that the revised rules are being enforced. Verify enforcement through new connection attempts.

## 6. Start and Verify PostgreSQL

Confirm that port 5433 is available before starting the service.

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

The local operating system username must correspond to an authorized PostgreSQL administrator role.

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

Confirm that no authentication parsing errors or trust rules remain.

## 7. Database Security Model

The local development environment uses two database roles.

| Role | Responsibility |
|---|---|
| Local administrator | Database ownership, schema management and migrations |
| abs_app | Restricted application data access |

The application role must not have administrative privileges or permission to modify database schemas.

A dedicated migration role is deferred until cloud deployment or production hardening.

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

Assign a strong, unique password using the interactive PostgreSQL command:

```text
\password abs_app
```

Never include passwords in SQL scripts, repository files or documentation.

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

Application permissions on individual tables and sequences will be granted as required during persistence implementation.

## 10. Application Connection Parameters

| Parameter | Value |
|---|---|
| Host | 127.0.0.1 |
| Port | 5433 |
| Database | abs_dev |
| Username | abs_app |
| Password | Stored securely outside the repository |

Test the application connection:

```bash
"$PG18_BIN/psql" \
  -h 127.0.0.1 \
  -p 5433 \
  -U abs_app \
  -d abs_dev \
  -W
```

The application must not use database administrator credentials.

## 11. Security Verification

The following scenarios were verified during ABS-22 implementation.

| Scenario | Expected result |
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

Table-level permissions were verified using a disposable test table, which was removed after testing.

No permanent banking tables were created as part of ABS-22.

## 12. Credential Management

Database credentials must remain outside source control.

Development credentials should be maintained using an appropriate local secret storage mechanism.

Application connection configuration and EF Core integration will be introduced separately.

Only synthetic customer and banking data may be used in the public demonstration environment.

## 13. Troubleshooting

### Port conflict

Verify which process is listening on port 5433:

```bash
lsof -nP -iTCP:5433 -sTCP:LISTEN
```

Confirm that the PostgreSQL 18 port setting is active and not commented out.

### Service availability

```bash
brew services list
"$PG18_BIN/pg_isready" -h localhost -p 5433
```

### Authentication failure

Verify the database username, password, connection port and applicable authentication rules.

Do not enable trust authentication to bypass authentication problems.

### Locale diagnostics

When invoking the PostgreSQL server executable manually, specify a valid installed locale if required:

```bash
LC_ALL=en_US.UTF-8 "$PG18_BIN/postgres" \
  -D "$PG18_DATA" -C port
```

### Existing PostgreSQL installations

Do not modify, migrate or remove unrelated PostgreSQL clusters when configuring ABS.

Use explicit executable paths and port numbers to avoid connecting to the wrong database server.

## 14. Production Considerations

This configuration is intended exclusively for local development.

Institutional and cloud deployments require additional security controls, including:

- Separate administrative, migration and runtime roles.
- Managed credential storage and rotation.
- Encrypted network connections.
- Network access restrictions.
- Database auditing and monitoring.
- Backup and recovery procedures.
- Database availability and disaster recovery planning.
- Security patch management.
- Table-specific and operation-specific access policies.

Production security requirements will be addressed during deployment architecture and security hardening.

## 15. Related Work

- ABS-22 — Create PostgreSQL development database.
- ABS-23 — Configure EF Core and PostgreSQL provider.
- ABS-20 — Database Persistence.
- ABS-100 — Customer and account relationship data model.

---