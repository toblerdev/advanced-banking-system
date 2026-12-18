# ABS Monetary Architecture

**Organization:** ToblerIQ

**Product:** Advanced Banking System (ABS)

**Jira:** ABS-25

**Document version:** 1.0

**Date:** December 18, 2026

**Status:** Domain implementation verified; pull request pending

---

## 1. Purpose

This document defines the monetary architecture of the
Advanced Banking System and records the implementation
completed under ABS-25.

The architecture establishes a consistent foundation for
financial precision, currency identity, monetary validation,
rounding, arithmetic, aggregation, and account lifecycle
management.

The initial operational release supports USD only.
The domain architecture accommodates future currency
expansion without authorizing unsupported currencies
for banking operations.

## 2. Architecture Principles

1. Financial values must be represented exactly.
2. Binary floating-point types must not be used for
   authoritative monetary values.
3. Every authoritative monetary value must have an
   explicit currency identity.
4. Monetary values must be immutable.
5. Currency precision must be validated before persistence.
6. Invalid customer-entered monetary amounts must be
   rejected rather than silently rounded.
7. Financial rounding must occur at explicitly authorized
   calculation boundaries.
8. Different currencies must not be implicitly combined.
9. Aggregate monetary capacity must be independent of
   individual account balance capacity.
10. Financial validation must precede account state changes.

Monetary storage precision, calculation precision and
presentation precision shall be independently governed.

Customer-facing monetary amounts shall be displayed
according to the applicable currency and locale, without
altering the underlying financial value.

## 3. Approved Design Decisions

| Decision | Title |
|---|---|
| ABS-25-DD-01 | Monetary Precision and Storage |
| ABS-25-DD-02 | Currency Identity and Minor-Unit Configuration |
| ABS-25-DD-03 | Rounding and Financial Posting Policy |
| ABS-25-DD-04 | Currency-Safe Arithmetic and Aggregation |
| ABS-25-DD-05 | Monetary Domain Representation and Validation |

These decisions govern both the implemented domain
foundation and the subsequent persistence, API, and
financial processing architecture.

## 4. Monetary Precision and Storage

### 4.1 Authoritative representation

C# decimal is the authoritative numeric representation
for individual monetary values.

The Money value object combines a decimal amount with
an immutable currency definition.

The approved PostgreSQL storage standard for individual
posted monetary values is:

    NUMERIC(19,4)

This provides:

| Attribute | Value |
|---|---:|
| Total precision | 19 |
| Fractional digits | 4 |
| Integer digits | 15 |
| Maximum physical value | 999,999,999,999,999.9999 |
| Minimum physical value | -999,999,999,999,999.9999 |

The maximum valid individual USD monetary amount is:

    999,999,999,999,999.99

Currency-specific precision rules apply independently
of the physical storage capacity.

The domain enforces these capacity rules under ABS-25.
Actual PostgreSQL monetary mappings and constraints
are deferred to subsequent persistence tasks.

### 4.2 Currency precision

| Currency | Minor-unit digits |
|---|---:|
| USD | 2 |
| EUR | 2 |
| JPY | 0 |
| KWD | 3 |

Examples:

| USD amount | Result |
|---|---|
| 100.25 | Accepted |
| 100.2500 | Accepted |
| 100.251 | Rejected |
| 0.001 | Rejected |
| 999999999999999.99 | Accepted |
| 1000000000000000.00 | Rejected |

Trailing zeros do not change the financial value.

Precision validation must never silently modify
the supplied amount.

### 4.3 Presentation

Storage precision must not dictate customer-facing
presentation.

For example, a stored USD value of 102.4800 should
normally be displayed as $102.48.

Presentation formatting must not modify the
authoritative monetary value.

### 4.4 Future calculation precision

Higher-precision representations may be required for:

- Accrued interest.
- Interest rates.
- Exchange rates.
- Percentage-based fees.
- Loan and mortgage calculations.
- Fractional residual balances.

Their final persistence specifications will be
established by the corresponding financial processing
design decisions.

## 5. Currency Architecture

### 5.1 Currency reference entity

The Currency entity provides an immutable definition
of a recognized currency.

Its attributes include:

- CurrencyId.
- CurrencyCode.
- CurrencyNumericCode.
- CurrencyName.
- MinorUnitDigits.
- IsSupported.
- IsActive.
- CreatedAt.
- UpdatedAt.

Numeric identifiers are used as internal identities.
ISO currency codes provide standardized business
identifiers.

ISO numeric codes are represented as strings to
preserve leading zeros.

### 5.2 Implemented currency definitions

| ID | Code | Numeric code | Minor units | Supported |
|---:|---|---|---:|---|
| 1 | USD | 840 | 2 | Yes |
| 2 | EUR | 978 | 2 | No |
| 4 | JPY | 392 | 0 | No |
| 6 | KWD | 414 | 3 | No |

EUR, JPY, and KWD are recognized domain definitions
used to verify currency compatibility and precision.

Their presence does not authorize operational
multi-currency banking.

Only USD is operationally supported.

### 5.3 Currency definition compatibility

Currency compatibility is evaluated using
Currency.HasSameDefinition().

Compatibility considers:

- Internal currency identity.
- Alphabetic currency code.
- Numeric currency code.
- Minor-unit precision.

Equivalent currency definitions do not need to
reference the same object instance.

Descriptive names, operational flags, and reference
timestamps are not part of monetary identity.

### 5.4 Currency governance

The approved governance hierarchy is:

    ABS currency reference
        |
        v
    Bank currency configuration
        |
        v
    Account product currency
        |
        v
    Account currency
        |
        v
    Monetary values

Platform currency definitions establish recognized
currency identities and precision.

Bank configuration determines operationally enabled
currencies and the institution's base currency.

Each account product has one assigned currency.

Each account inherits its currency from its product.
The account currency is retained independently and
must remain consistent with its authoritative balance.

Changing the currency of an existing account is not
a normal product reassignment operation.

### 5.5 Historical currency integrity

Future currency disablement must not delete or
reinterpret existing financial records.

New-business eligibility must be distinguished from
authorized historical servicing and settlement.

The current USD-only implementation does not
implement the complete historical servicing policy
for withdrawn platform currencies.

## 6. Money Value Object

### 6.1 Responsibilities

Money is an immutable, sealed domain value object.

It is responsible for:

- Exact monetary amount representation.
- Currency identity.
- Currency precision validation.
- Individual monetary capacity validation.
- Currency-compatible arithmetic.
- Monetary equality.
- Currency-compatible ordering.

Money has no independent database identity.

It does not depend on database access, external
services, or artificial intelligence.

### 6.2 Construction

Authoritative monetary values are constructed through:

    Money.Create(amount, currency)
    Money.Zero(currency)

Construction rejects invalid precision, missing
currency definitions, and amounts outside the
approved monetary storage capacity.

Negative Money values are permitted.

Whether a negative value is valid for a particular
account, product, or transaction is determined by
the corresponding business rules.

### 6.3 Example

```csharp
Currency usd = Currency.CreateUsd(DateTimeOffset.UtcNow);

Money first = Money.Create(100.25m, usd);
Money second = Money.Create(25.75m, usd);

Money result = first.Add(second);

// result.Amount == 126.00m
// result.CurrencyCode == "USD"
```

### 6.4 Immutability

Monetary arithmetic returns new Money instances.

Existing monetary values are not modified.

Account aggregates control the replacement of their
authoritative monetary balances.

Immutability alone does not provide database
concurrency control or transaction atomicity.

### 6.5 Precision validation

Money uses decimal.Round as a validation comparison.

The rounded comparison value is not substituted for
the original supplied amount.

This ensures that invalid fractional monetary units
are rejected rather than silently corrected.

## 7. Rounding Architecture

### 7.1 Implemented rounding methods

The MonetaryRoundingMethod enumeration defines:

| Method | Behavior |
|---|---|
| HalfToEven | Nearest value; midpoint ties to even |
| HalfAwayFromZero | Nearest value; midpoint ties away from zero |
| TowardZero | Directed rounding toward zero |
| TowardPositiveInfinity | Directed rounding toward positive infinity |
| TowardNegativeInfinity | Directed rounding toward negative infinity |

The MonetaryRounding service provides:

    Round(amount, decimalPlaces, roundingMethod)

    RoundToMoney(amount, currency, roundingMethod)

The caller must explicitly supply a rounding method.

Invalid rounding methods and calculation precision
values are rejected.

### 7.2 Financial posting policy

Half-to-even is the approved general default for
calculated financial amounts where permitted by
applicable contractual and regulatory requirements.

The current rounding service does not automatically
resolve financial calculation policies.

Future policy resolution must consider:

1. Mandatory legal and regulatory requirements.
2. Applicable contractual requirements.
3. Approved product-specific policies.
4. Approved bank defaults.
5. Permitted ABS platform defaults.

Where a required policy cannot be resolved,
financial posting must fail closed.

### 7.3 Customer-entered amounts

Customer-entered deposits, withdrawals, and transfers
must satisfy the applicable currency precision.

They must not be silently rounded to become valid.

Explicit rounding is intended for authorized
calculated financial amounts.

### 7.4 Future interest calculation example

For a balance of $10,000 at 4.25 percent annual
interest over 30 days using a 365-day basis:

- Rounding daily interest to $1.16 produces $34.80.
- Retaining intermediate precision and rounding
  at the final posting boundary produces $34.93.

The applicable financial calculation policy must
determine the required rounding boundary.

Residual handling, accrual persistence, policy
versioning, and interest calculation engines are
outside the ABS-25 implementation scope.

## 8. Currency-Safe Arithmetic

### 8.1 Implemented operations

Money provides explicit methods for:

- Addition.
- Subtraction.
- Equality.
- Ordering.

Addition, subtraction, and ordering require compatible
currency definitions.

Equality considers both monetary amount and currency.

For example:

    USD 100.00 + USD 25.00 = USD 125.00

    USD 100.00 + EUR 25.00 = rejected

    USD 0.00 equals EUR 0.00 = false

Arithmetic results must satisfy the approved
individual monetary capacity.

Overflow must be reported explicitly.

### 8.2 Future calculated monetary operations

Scalar multiplication, division, allocation,
financial ratios, and foreign exchange conversion
require additional calculation policies.

These operations must distinguish calculated amounts
from authoritative posted monetary values.

Implicit currency conversion is prohibited.

## 9. Monetary Aggregation

### 9.1 Aggregate representation

MonetaryTotal represents an exact monetary aggregate
using BigInteger minor units and a currency definition.

This separates aggregate monetary capacity from the
capacity of an individual Money value.

Aggregate totals may exceed the approved storage
capacity of an individual account.

### 9.2 Aggregation services

MonetaryAggregation provides:

    Sum(amounts, currency)

    SumByCurrency(amounts)

Sum requires a specified currency and rejects
incompatible monetary values.

SumByCurrency groups values by compatible currency
definitions and returns separate totals.

Grouped results are read-only and ordered by
currency code.

### 9.3 Empty collections

An empty single-currency aggregation returns zero
in the explicitly supplied currency.

An empty grouped aggregation returns an empty
collection.

A currency-independent monetary zero is not used.

### 9.4 Exact decimal conversion

MonetaryTotal.ToDecimal() converts an aggregate to
decimal only when the value can be represented
exactly.

An unrepresentable aggregate produces an explicit
failure rather than rounding or truncation.

### 9.5 Future database aggregation

Database queries must preserve currency identity.

Conceptual example:

```sql
SELECT CurrencyId,
       SUM(CurrentBalance) AS TotalBalance
FROM Account
GROUP BY CurrencyId;
```

This example represents approved future architecture,
not an implemented ABS-25 database schema.

## 10. Account Product Integration

AccountProduct now retains:

- Currency.
- CurrencyId.
- CurrencyCode.
- MinimumOpeningDepositAmount.
- MinimumBalanceAmount.

MinimumOpeningDepositAmount and MinimumBalanceAmount
are authoritative Money values.

The existing decimal properties remain compatibility
projections.

Product monetary requirements must conform to the
product currency and individual monetary capacity.

Unsupported currencies cannot be assigned to
operational account products.

Product reassignment compatibility evaluates currency
definitions and authoritative monetary minimums.

## 11. Bank Account Integration

BankAccount now retains:

- Currency.
- CurrencyId.
- CurrencyCode.
- CurrentBalance.

CurrentBalance is the authoritative Money value.

The existing Balance property is a read-only decimal
projection of CurrentBalance.Amount.

New accounts are initialized with an explicit
currency-specific zero balance.

Reconstitution validates persisted balance inputs
against the assigned currency.

Deposit operations validate monetary precision and
capacity before replacing the authoritative balance.

Rejected operations must preserve the existing
account state and monetary balance.

The current domain deposit operation does not
implement persistent double-entry financial posting.

## 12. Bank Currency Configuration

BankConfiguration now retains:

- BaseCurrency.
- BaseCurrencyId.
- BaseCurrencyCode.
- EnabledCurrencies.

EnabledCurrencies is exposed as a read-only
collection.

Configuration validation rejects:

- Missing currency definitions.
- Empty enabled-currency collections.
- Unsupported or inactive currencies.
- Duplicate or conflicting currency identities.
- A base currency absent from the enabled collection.

IsCurrencyEnabled() evaluates operational support,
active status, and compatible currency definitions.

New bank configurations initialize with USD as
the base and enabled currency.

Persistent bank currency configuration and
administrative currency management remain deferred.

## 13. Financial Evidence Integration

### 13.1 Opening funding evidence

AccountOpeningFundingEvidence retains authoritative
Money values for:

- QualifyingOpeningFundingAmount.
- ResultingLedgerBalanceAmount.

Both values must have compatible currency definitions.

The original decimal constructor remains available
for compatibility and constructs USD monetary values.

The typed Create factory accepts explicit Money
values.

Evidence construction does not independently
authorize an account opening operation.

### 13.2 Closure financial clearance

AccountClosureFinancialClearance retains an
authoritative LedgerBalanceAmount Money value.

The original decimal constructor remains available
for compatibility and constructs a USD monetary value.

The typed Create factory accepts an explicit
Money value.

Nonzero and negative evidence values can be
represented for financial eligibility evaluation.

Financial clearance flags retain their existing
meaning and validation requirements.

## 14. Account Lifecycle Monetary Validation

### 14.1 Account opening

Account opening requires:

- Existing lifecycle eligibility.
- Valid ownership and relationship evidence.
- An enabled account currency.
- Complete and verified funding evidence.
- Compatible account and funding currencies.
- Satisfaction of the product minimum opening deposit.
- Satisfaction of the product minimum resulting balance.

Monetary comparisons use authoritative Money values.

Opening eligibility does not itself post funds or
modify the authoritative account balance.

The initial hosted preview will support zero-balance
account opening subject to its approved product and
access-control requirements.

### 14.2 Account termination

Account closure and cancellation require:

- Existing lifecycle eligibility.
- Complete and verified financial clearance.
- Compatible account and clearance currencies.
- Exact reconciliation of the clearance and account
  monetary balances.
- An exact currency-specific zero balance.
- Satisfaction of existing financial obligations,
  restriction, ownership, and archival requirements.

A zero balance in another currency cannot satisfy
financial clearance.

### 14.3 Shared lifecycle integrity

Lifecycle validation checks that:

- The account currency is supported.
- The account currency matches its assigned product.
- The account currency matches its authoritative balance.

Bank currency enablement is checked specifically for
account opening.

Future historical servicing rules must address
platform currency support withdrawal separately.

## 15. Repository and API Compatibility

The existing repository and application service
decimal return contracts remain unchanged.

InMemoryAccountRepository now uses currency-aware
monetary aggregation internally.

The existing account total endpoint continues to
receive an exact decimal result from the repository.

Current API monetary serialization remains unchanged.

ABS-103 will establish the explicit DTO and exact
decimal-string API contracts.

Illustrative future response:

```json
{
  "accountId": 1001,
  "currencyCode": "USD",
  "currentBalance": "2500.00"
}
```

JavaScript binary floating-point numbers must not
become the authoritative representation for future
financial calculations.

## 16. Persistence Architecture

The approved future relational representation
flattens monetary values into their owning records.

Conceptual account fields include:

| Field | Proposed representation |
|---|---|
| AccountId | Numeric primary key |
| CurrencyId | Numeric foreign key |
| CurrentBalance | NUMERIC(19,4) |

Money does not require a separate identity table.

Future EF Core mappings must preserve currency
identity, precision, capacity, and aggregate
invariants during reconstitution.

PostgreSQL may round input to the declared column
scale before evaluating constraints.

Therefore, application and domain precision
validation must occur before persistence.

Database constraints provide an additional
integrity defense, not a replacement for domain
validation.

Invalid persisted financial values must not be
silently rounded or repaired during reconstitution.

## 17. Future Financial Posting Architecture

Future transaction processing will use the approved
minimal double-entry ledger architecture.

The same authorized posted monetary amount must
drive the ledger entries and persisted account
balance updates.

These updates must occur within a single atomic
database transaction.

Financial posting must address:

- Transaction authorization.
- Idempotency.
- Concurrency control.
- Available balance validation.
- Ledger reconciliation.
- Reversals.
- Financial audit records.
- Applicable calculation and rounding policies.

Reversals must preserve the original posted amount
rather than recalculate it using current policies.

These capabilities are not implemented by ABS-25.

## 18. Implementation File Register

### 18.1 New production files

| Directory under src/ABS.Domain | File |
|---|---|
| Constants | CurrencyConstants.cs |
| Constants | MoneyConstants.cs |
| Entities | Currency.cs |
| Enums | MonetaryRoundingMethod.cs |
| Services | MonetaryAggregation.cs |
| Services | MonetaryRounding.cs |
| ValueObjects | Money.cs |
| ValueObjects | MonetaryTotal.cs |

### 18.2 Modified production files

- ABS.Domain/Constants/AccountProductConstants.cs
- ABS.Domain/Entities/AccountProduct.cs
- ABS.Domain/Entities/BankAccount.cs
- ABS.Domain/Entities/BankConfiguration.cs
- ABS.Domain/Services/ProductReassignmentCompatibilityEvaluator.cs
- ABS.Domain/Validation/AccountLifecycleValidator.cs
- ABS.Domain/ValueObjects/AccountClosureFinancialClearance.cs
- ABS.Domain/ValueObjects/AccountOpeningFundingEvidence.cs
- ABS.Infrastructure/Repositories/InMemoryAccountRepository.cs

### 18.3 New unit test files

- CurrencyTests.cs
- CurrencyValidationTests.cs
- MoneyTests.cs
- MoneyValidationTests.cs
- MoneyArithmeticTests.cs
- MonetaryRoundingTests.cs
- MonetaryAggregationTests.cs
- MonetaryTotalTests.cs
- MonetaryDomainIntegrityTests.cs

### 18.4 Modified unit test files

- AccountLifecycleEvidenceTests.cs
- AccountLifecycleOpeningTests.cs
- AccountLifecycleTerminationTests.cs
- AccountProductReconstitutionTests.cs
- AccountProductTests.cs
- AccountProductValidationTests.cs
- AccountsServiceTests.cs
- BankAccountTests.cs
- BankAccountValidationTests.cs
- BankConfigurationAggregateIntegrityTests.cs
- BankConfigurationReconstitutionTests.cs
- BankConfigurationTests.cs
- BankConfigurationValidationTests.cs
- EffectiveProductConfigurationResolverValidationTests.cs
- EffectiveProductConfigurationTests.cs
- ProductReassignmentCompatibilityEvaluatorTests.cs
- ReferenceEntityIntegrityTests.cs

### 18.5 Modified integration test files

- AccountsEndpointTests.cs

### 18.6 Documentation

- docs/development/monetary-architecture.md

The final implementation register contains 45 files,
including this documentation file.

## 19. Verification Results

Verification date: December 18, 2026.

| Metric | Result |
|---|---:|
| Sprint 2 baseline tests | 3,228 |
| ABS-25 additional tests | 1,149 |
| Unit tests | 4,327 |
| Integration tests | 50 |
| Total passing tests | 4,377 |
| Failed tests | 0 |
| Skipped tests | 0 |
| Test count increase | 35.6% |
| Account opening tests | 78 |
| Account termination tests | 114 |
| Lifecycle and restriction tests | 1,507 |
| Database diagnostic checks | 12 |
| Database diagnostic failures | 0 |
| Projects compiled | 7 |
| Compilation warnings | 0 |

The test count increase is not a measurement of
source-code coverage percentage.

### 19.1 Verification commands

```bash
dotnet clean ABS.slnx --configuration Release

dotnet build ABS.slnx \
  --configuration Release \
  -warnaserror

dotnet test ABS.slnx \
  --configuration Release \
  --no-build \
  --verbosity normal

dotnet run \
  --project tools/ABS.DatabaseCheck/ABS.DatabaseCheck.csproj \
  --configuration Release \
  --no-build

git diff --check
```

### 19.2 Database verification limitations

Database diagnostics verify PostgreSQL and EF Core
connectivity, configuration, and negative connection
handling.

They do not verify monetary column mappings,
monetary database constraints, financial posting,
or ledger reconciliation.

## 20. Known Limitations and Technical Follow-Up

### 20.1 Currency reference timestamp

AccountProduct currently uses a fixed internal
currency reference timestamp when resolving currency
definitions.

This is a temporary domain integration mechanism.

It must be replaced by authoritative currency
reference persistence during the corresponding
mapping and reference-data implementation.

### 20.2 Compatibility contracts

Existing decimal constructors, properties, repository
interfaces, and API serialization remain available.

They must not become independent sources of
authoritative financial state.

### 20.3 Operational currency limitations

USD is the only supported operational currency.

Certain inactive-currency, currency disablement,
and conflicting-definition scenarios cannot currently
be constructed through valid public domain contracts.

Additional tests will be required when operational
multi-currency management is implemented.

### 20.4 Funded account opening

Existing funded-opening evidence semantics are
preserved.

Account opening eligibility does not perform
financial posting or independently reconcile
resulting funding evidence against a persisted ledger.

Persistent funded opening requires atomic financial
transaction processing.

## 21. Subsequent Implementation Dependencies

| Task | Responsibility |
|---|---|
| ABS-172 | Preview persistence mapping and constraints |
| ABS-126 | Authoritative reference-data seeding |
| ABS-26 | Reproducible database migrations |
| ABS-27 | Synthetic development data |
| ABS-28 | EF Core repositories and persistence integration |
| ABS-103 | Explicit API DTO and monetary serialization contracts |
| ABS-38 | Persistent account opening workflow |

Future financial processing work will implement:

- Double-entry ledger posting.
- Deposits, withdrawals, and transfers.
- Interest accrual and posting.
- Financial calculation policy management.
- Residual and allocation policies.
- Foreign exchange.
- Operational multi-currency banking.
- Financial reconciliation and audit controls.

## 22. Conclusion

ABS-25 establishes the verified monetary domain
foundation for the Advanced Banking System.

The architecture provides exact monetary
representation, immutable financial values,
currency-aware arithmetic, explicit rounding,
exact aggregation, and monetary lifecycle validation.

Subsequent persistence and financial processing
implementations must preserve these invariants.

ABS-25 does not establish production readiness or
complete financial transaction processing capability.

---

ToblerIQ | Advanced Banking System
