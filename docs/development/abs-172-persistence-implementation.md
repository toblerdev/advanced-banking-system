# ABS-172 — January Preview Persistence Implementation

## 1. Purpose

ABS-172 implements the initial persistence model for the
Advanced Banking System (ABS) January 2027 hosted preview.

This implementation follows the approved ABS-100 persistence
design decisions and ABS-25 monetary architecture.

The initial preview supports individual customers, checking
and savings products, customer-account relationships, account
restrictions, and bank configuration.

The persistence model is not authorization to expose banking
write operations.

## 2. Architecture

The persistence implementation uses:

- .NET 10 and Entity Framework Core 10
- PostgreSQL through Npgsql
- BankingDbContext in ABS.Infrastructure
- Explicit EF Core entity configurations
- Persistence records separate from domain entities
- Explicit persistence-to-domain mapping
- PostgreSQL schemas for logical data separation

Domain entities remain independent of EF Core.

BankingDbContext is separate from the existing
VerificationDbContext used for database connectivity checks.

## 3. Implemented Persistence Components

### Reference and Configuration Data

- Currency
- CustomerType
- CustomerStatus
- AccountType
- AccountStatus
- RelationshipRole
- RestrictionType
- BankConfiguration

### Customer Data

- Customer
- IndividualCustomer

### Account Data

- AccountProduct
- Account
- CustomerAccount
- AccountRestriction

### Audit Data

- CreationAudit

CreationAudit is designed to record successful CUSTOMER
and ACCOUNT creation events without customer PII.

## 4. Data Integrity

The EF Core model configures applicable:

- Primary keys
- Foreign keys
- Composite keys
- Unique constraints and indexes
- Check constraints
- Restrictive deletion
- Required field constraints
- Monetary precision
- Currency relationships
- Timestamp requirements

Account monetary amounts use NUMERIC(19,4).

The model preserves the distinction between stored monetary
precision and customer-facing currency display precision.

The account/product currency relationship uses a composite
foreign key to prevent mismatched currency identities.

These constraints are configured in EF Core metadata.
Their behavior against a migrated PostgreSQL database
requires subsequent integration verification.

## 5. Optimistic Concurrency

The following mutable persistence records use PostgreSQL
xmin optimistic concurrency:

- CustomerRecord
- AccountRecord
- AccountProductRecord

EF Core metadata tests verify:

- The Version property uses uint
- The mapped column is xmin
- The property is a concurrency token
- The value is generated on add or update

These tests do not establish live database concurrency
behavior. Database conflict tests remain required.

## 6. Domain Reconstitution

Persistence mappers reconstruct domain entities through
approved validation and reconstitution contracts.

The implementation avoids treating database records as
domain entities and does not introduce EF Core dependencies
into ABS.Domain.

## 7. Creation Audit

The initial creation audit record includes:

- CreationAuditId
- EntityType
- EntityId
- ActorId
- OccurredAt
- CorrelationId
- Reason

EntityType is restricted to CUSTOMER and ACCOUNT.

The audit model does not itself enforce:

- Append-only database permissions
- Authenticated actor identity
- PII sanitization of incoming values
- Atomic creation and audit persistence

These controls must be enforced before enabling creation
endpoints.

## 8. Verification Baseline

Stage 3J verification:

- Release build: successful
- Unit tests: 4,549 passed
- Integration tests: 50 passed
- Total automated tests: 4,599 passed
- Build warnings: 0
- Build errors: 0
- git diff --check: clean

The existing integration suite passing does not imply
that the new persistence schema has been deployed or
tested against a live PostgreSQL database.

## 9. Deferred Implementation

### ABS-26 — Initial Migrations

Generate, review and apply reproducible PostgreSQL
migrations. Verify physical schema constraints and
migration repeatability.

### ABS-126 — Reference Data Seeding

Install approved stable system reference records.
Verify identifiers, codes and nonassignable values.

### ABS-27 — Synthetic Fixtures

Create reproducible fictional customers, products,
accounts and ownership relationships.

### ABS-28 — Scoped Persistence

Implement scoped repositories, persistence lifecycle,
transaction boundaries and restart persistence.

### ABS-171 — Controlled Creation Services

Implement validated customer creation, account opening,
required ownership, controlled API access and fail-closed
authorization.

### ABS-173 — Release Verification

Verify live PostgreSQL integrity, rejected operations,
duplicate handling, transaction rollback, concurrency,
authorization and hosted preview release gates.

## 10. History and Transaction Boundaries

The initial implementation includes a creation audit
persistence model.

Broader customer, account, relationship, restriction and
configuration history workflows are not implemented in
this stage.

Required creation history and audit records must be
persisted atomically with successful creation operations
before write functionality is enabled.

The current model alone does not guarantee this behavior.

## 11. Release Restrictions

Until all required integrity and security controls pass:

- Do not expose unrestricted banking write endpoints.
- Do not allow customer creation without required audit.
- Do not allow account creation without required ownership.
- Do not permit partially committed creation workflows.
- Do not expose real customer information in the preview.
- Do not treat EF metadata tests as physical database tests.

The January hosted preview must use synthetic data.

If required write controls cannot be verified, use the
approved read-only preview fallback.

## 12. ABS-172 Completion Boundary

ABS-172 delivers the initial persistence model, mappings,
configured integrity constraints and concurrency metadata.

Its Jira acceptance criteria also depend on transaction,
migration, seed, repository and workflow verification
performed through related Sprint 3 tickets.

ABS-172 must not be considered sufficient authorization
to release creation functionality independently.

Completion requires final acceptance review, verified
dependency ownership and documented implementation evidence.
