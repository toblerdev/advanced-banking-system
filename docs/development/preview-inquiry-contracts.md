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
