# ABS-174 inquiry-only preview

Public access is off by default. This release has a write quota of zero.
All non-GET requests under `/api` return 403 unless already throttled.
The creation feature flag cannot override this. No live AI, transaction,
customer creation or account opening endpoint is available.

## Publication and revocation

Use an isolated synthetic database with a read-only application role.
Verify the seed and authorization for ABS_DEMO_V1 before publishing.
Under `Preview:PublishedCustomers`, set a canonical customer number to
its verified positive database ID. For example, set
`Preview__PublishedCustomers__DEMO0001=42` only if DEMO0001 has ID 42.
GET /api/preview/customers/DEMO0001 returns one minimized customer.
The number, ID, names and birth date must match the seed. Search is limited to published fixtures. Unpublished or mismatched records return
404. Missing persistence for a published number returns 503.

The separate GET /api/customers/{id} route requires a signed bearer
token with abs:customer:read and an issuer/subject grant. Configure
Authentication:Authority and Authentication:Audience through the host.
Replace legacy identity keys with indexed values, for example

```json
{
  "Preview": {
    "CustomerAccess": [
      {
        "Issuer": "https://identity.example",
        "Subject": "demo-operator",
        "CustomerIds": [42]
      }
    ]
  }
}
```

Use the exact token issuer including any trailing slash. Duplicate or
invalid ID grants deny access. Remove the grant or publication from all
configuration sources to revoke it. Reloadable settings take effect on
the next request. Restart every instance for environment changes.
Verify 404 using the old token or public URL. Revoke the dataset in
PostgreSQL to stop both paths. Keep tokens out of URLs and logs.

## Limits and operations

Kestrel limits request lines to 2 KiB, headers to 16 KiB and bodies to
zero. Only the public search route accepts a query under /api/preview. The API applies fixed
one-minute windows of 300 requests per process and 30 per direct peer
with no queue. Excess requests return 429. Throttled peer attempts
consume the outer process budget. Counters reset on restart. Health
checks are outside this budget. A reverse proxy shares its peer limit
across visitors. Apply edge limits and strip untrusted forwarded headers
before hosting. Suppress raw paths, query strings and credentials at the
proxy. Use aggregate status counts to monitor denials and throttling.

Before reset, remove publication and grants, disable dataset access and
confirm denial. Restore the verified isolated synthetic snapshot, verify
fixture IDs and authorization, then selectively republish and smoke-test.
Never reuse production snapshots. Configure GCP budget alerts and monitor
VM, egress and log volume under ABS-176. Alerts do not stop spending.
Withdraw public routing on unexpected spend or isolation failures.

ABS-173 must verify real PostgreSQL authorization, HTTPS, proxy behavior
and reset before release. Keep writes disabled until isolated creation,
identity generation, ownership checks, quotas and rollback are verified.
