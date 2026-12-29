# Phase completion tracker

## Phase 2 — in progress

- Migration `20261223055152_Phase2ServiceCatalogue` was applied to the existing ServiceHub
  database. Existing Identity and profile row counts were unchanged.
- Catalogue and professional-service API and frontend changes are present.
- The sample catalogue seed was applied twice: 45 services were inserted on the first run,
  the three existing services and both existing professional associations were preserved,
  and the second run made no changes. Six categories now each contain eight active services.
- Anonymous SQL-backed API browsing, filtering, pagination and all six static images were
  checked; the frontend browse and image fallback checks used a temporary local proxy.
- Automated HTTP authorization tests use fake services; they are not SQL integration tests.
- The full test suite was not run because Development-host tests can load local User Secrets.
  SQL-backed authenticated business flows and authenticated browser workflows remain unverified.
- Inspection-fee configuration remains unresolved; no fee or payment behavior was added.
- An Admin account was not verified during these catalogue checks.

## Phase 3 — in progress

- `ServiceRequests` is added through migration `20261224065131_Phase3ServiceRequests`;
  migration application to the existing ServiceHub database is tracked in the final verification.
- Customer create/list/details/cancel endpoints enforce the Customer role and `oid`-resolved
  profile ownership. Location is stored as a request-bound address/coordinate snapshot.
- Customer dashboard request counts, create form, list and details/cancellation pages are present.
- A database-backed worker closes due Open requests once per minute; quote/booking expiry
  protection remains a required extension before those future relationships are introduced.
- Attachments, saved locations, Photon/map selection and professional request discovery are
  not implemented. Phase 3 remains in progress pending final migration, UI and test verification.