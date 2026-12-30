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
- Inspection-fee configuration was not part of the Phase 2 catalogue checks.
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

## Phase 4 — in progress

- Professional discovery endpoints list matching Open, unexpired, active-catalogue requests.
- Quotation submission and professional-owned quotation APIs are implemented.
- `Quotations` uses a unique `(ProfessionalProfileId, ServiceRequestId)` index and restricted
  relationships.
- Migration `20261229072824_Phase4ProfessionalQuotations` was applied to the existing
  `ServiceHub` database. Counts of existing customer, professional, category, service,
  ProfessionalServices and ServiceRequest rows were unchanged; individual row contents were not compared.
- Customer-owned quotation list, detail and dashboard APIs and customer pages were added. Migration
  `20261229093116_Phase4RequestLocality` added an optional locality to the existing database.
- The full backend suite passed 52 tests using an isolated SQL database, a synthetic User Secrets
  identifier and serial test collections. An initial parallel run failed with disposed test hosts;
  another failed because the isolated host lacked JWT configuration.
- Browser verification of the new pages remains outstanding. Attempts to run a synthetic mocked
  flow did not complete, and existing user sessions were not used.
- Frontend lint passed; frontend production build passed with the existing bundle-size advisory.
- Inspection fee configuration and service-completion expiry remain deferred to later approved
  workflows. Customer acceptance, rejection, negotiation, booking and revised offers are not
  implemented.
- Quotations issued in Phase 4 were capped by request expiry and retain their persisted expiry.
  The earlier quotation migration's rollback drops the quotation table and must not be used where
  quotation data must be retained.

## Phase 5 — in progress

- Direct requests remain independently quotable by multiple professionals. Inspection-required
  requests use an exclusive assignment with SQL Server locking and a filtered unique index; the
  assigned professional must record completion before submitting an inspection quotation.
- Assigned inspection professionals alone receive the full service address and landmark. Other
  professionals do not receive the assigned request in discovery or its address/contact details.
  Customer and professional views identify the other party by display name and profile ID without
  exposing phone details.
- Customer received-quotation cards show request/service identity, professional identity, amount,
  status, experience when available, inspection fee terms and dates. The inspection fee is not
  represented as actual payment status. The customer page no longer links back to the customer's
  own location.
- Newly issued quotations expire seven days after submission. Existing quotation timestamps are
  not changed; professionals cannot submit after the request expiry timestamp. Request expiry
  checks submitted quotation timestamps directly.
- Per-service inspection-fee configuration and immutable quotation fee snapshots are implemented.
  `20261229111533_Phase5InspectionFees` was already applied to the existing ServiceHub
  development database. `20261230064803_Phase5InspectionAssignments` was applied there with
  approval on 2026-12-30; existing row counts were unchanged.
- The professional dashboard error was `Invalid object name 'InspectionAssignments'` from
  `GET /api/v1/professional/quotations/summary`, caused by that pending migration.
- A professional's Available Requests list and count include their own assigned inspection
  requests (without the address), so they can return to complete and quote them.
- Verification on 2026-12-30: `dotnet build backend\\ServiceHub.sln -c Release` succeeded with
  0 warnings and 0 errors. `dotnet test backend\\ServiceHub.sln -c Release --no-build --no-restore`
  passed 56/56 tests (0 failed, 0 skipped) using the isolated SQL Server test database and
  Production hosting configuration.
- `npm.cmd run lint` passed. `npm.cmd run build` passed with the existing advisory that the main
  minified bundle exceeds 500 kB.
- Browser check with synthetic accounts against a temporary API and throwaway database: the
  professional dashboard, My Quotations, Available Requests and customer Received Quotations
  pages loaded without failed requests and showed names with profile IDs. It was not repeated
  with real accounts on the development database.
- Login now survives a browser refresh through `sessionStorage` and `GET /api/v1/auth/me`.
  Checked in a browser with synthetic Customer and Professional accounts on a temporary API
  and database: refresh, direct protected routes, role redirects, logout, rejected and expired
  tokens, and an unreachable server. Backend tests passed 56/56; frontend lint and build passed.
- No User Secrets values were accessed.
- Customer acceptance, rejection, Decide Later, negotiation, booking, appointment scheduling and
  payment workflows remain out of scope or unimplemented. The integration test simulates a
  persisted rejected quotation state to verify assignment release; it does not verify a customer
  rejection API or UI. Assignment expiry/cancellation when a professional never completes an
  inspection remains a business-rule question.