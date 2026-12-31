# ABS-103 preview inquiry contracts

Call the application model's `FromDomain` mapper only after authorizing the
requested resource. Mapping does not grant access. Domain creation and
reconstitution validate business numbers. Both mappers reject unassigned
or negative internal IDs.

## CustomerInquiryResult

The scoped customer inquiry returns these JSON fields for an individual.

| Field | Meaning |
| --- | --- |
| customerId | Positive Int64 internal lookup key |
| customerNumber | Business number as text, for example DEMO0001 |
| displayName | First and last names of the synthetic individual |
| customerStatusId | Customer status reference key (1 pending, 2 active, 3 inactive, 4 deceased) |

## AccountInquiryResult

ABS-107 can use this response for each authorized associated account.
The existing disabled account routes remain disabled.

| Field | Meaning |
| --- | --- |
| accountId | Positive Int64 internal lookup key |
| accountNumber | Business number as text, preserving leading zeros |
| productCode | Product identifier such as BASIC_CHECKING |
| accountType | Checking or Savings |
| accountStatusCode | PE pending, OP open, DO dormant, CL closed, CA cancelled |
| currentBalance | Exact decimal string with currency minor-unit precision, e.g. "2500.00" for USD |
| currencyCode | Currency of the balance, for example USD |

Keep business numbers as strings. For React, use lossless JSON parsing
for Int64 values outside JavaScript's safe integer range. Keep
`currentBalance` as text or parse it with a decimal library for arithmetic.
The format uses a period as the decimal separator and no grouping separators. Never use a display number as an
internal lookup key. Birth dates, middle names, ownership links, audit
metadata and product rules are excluded.

## ABS-105 customer search

- GET `/api/preview/customers?q=Parker` searches explicitly published synthetic fixtures.
- GET `/api/customers?q=DEMO0001` requires the same JWT permission and
  issuer/subject grants as customer detail. Public visibility adds no operator grant.

Supply exactly one `q` parameter of up to 64 decoded characters. Use a
positive Int64 ID, an exact DEMO number with four digits or part of a
synthetic display name (at least two ASCII letters, spaces allowed).
Text matching ignores case. Never enter real data or record search URLs in logs.

A successful response is a JSON array of up to ten CustomerInquiryResult
objects. No match or no visible match returns 200 with `[]`. Invalid input
returns 400. The existing throttling and write restrictions still apply.
For the ten-fixture preview, name and number searches inspect at most
the first ten assigned IDs in ascending order or the ten canonical
public candidates in seed order. Remove stale grants before publishing.
Direct ID queries check the requested ID against the full scope.
