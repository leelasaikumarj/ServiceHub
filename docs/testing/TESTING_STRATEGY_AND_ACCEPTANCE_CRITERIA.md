# ServiceHub – Testing Strategy & Acceptance Criteria

## Phase 3 request verification

`ServiceRequestSqlServerTests` uses an isolated SQL Server database and Production-mode
`WebApplicationFactory` configuration. It verifies request persistence and independent duplicate
requests, owner-only listing/details, role enforcement, active-service validation, invalid
coordinates/request types, cancellation state and repeated-cancel rejection, and idempotent
expiry processing. It uses synthetic users and catalogue data; Development User Secrets are not
loaded. The quote/booking expiry-protection case is deferred because those entities and
relationships do not exist yet. Browser form workflows are manually verified; no frontend test
runner is configured in the project.

**Document:** Testing Strategy & Acceptance Criteria  
**Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Project:** ServiceHub  
**Backend:** ASP.NET Core Web API  
**Frontend:** React + TypeScript + Vite  
**Database:** SQL Server  
**Backend Testing:** xUnit  
**Frontend Testing:** Vitest + React Testing Library  

---

# 1. Purpose

This document defines the testing strategy and acceptance criteria for ServiceHub.

Its objectives are:

- Verify that every feature works according to the approved requirements.
- Validate business workflows from beginning to end.
- Prevent unauthorized access and data leakage.
- Verify database integrity.
- Detect concurrency and financial calculation issues.
- Ensure the frontend behaves correctly.
- Establish measurable completion criteria for each development phase.

Testing must happen continuously, not only after the entire application is developed.

# 2. Testing Principles

1. Every implemented feature must have corresponding tests.
2. Business rules must be tested at the backend.
3. Frontend validation must not replace backend validation.
4. Financial calculations require dedicated tests.
5. Authorization must be tested for every protected operation.
6. Database constraints must be tested.
7. Important workflow transitions must be tested.
8. Failed operations must not leave partially updated records.
9. Background jobs must be tested for duplicate execution and application restarts.
10. A development phase is complete only after its acceptance criteria pass.

# 3. Testing Levels

## 3.1 Unit Testing

Purpose: Test individual classes and business logic independently.

Examples:

- Quotation validation.
- Inspection-credit calculation.
- Commission calculation.
- Booking eligibility.
- Request expiry rules.
- Appointment state transitions.
- Authorization policies where applicable.

Tools:

- xUnit.
- FluentAssertions (optional).
- Moq or NSubstitute (optional).

## 3.2 Integration Testing

Purpose: Verify that multiple backend components work together.

Examples:

- API controller to application service.
- Application service to repository.
- EF Core database operations.
- Authentication and authorization.
- SignalR authorization.
- Background job processing.

Tools:

- xUnit.
- ASP.NET Core integration testing.
- Microsoft.AspNetCore.Mvc.Testing.
- SQL Server test database.

## 3.3 API Testing

Purpose: Verify API endpoints, request validation, response structure, status codes, and authorization.

Tools:

- Swagger UI.
- Postman.
- ASP.NET Core integration tests.

## 3.4 Frontend Testing

Purpose: Verify React components, forms, routes, and user interactions.

Tools:

- Vitest.
- React Testing Library.
- MSW for API mocking, where useful.

## 3.5 End-to-End Testing

Purpose: Test complete user journeys across the frontend and backend.

Tool:

- Playwright.

Examples:

- Customer registration to request creation.
- Professional quotation submission.
- Customer quotation acceptance.
- Appointment selection.
- Service completion and payment recording.

## 3.6 Security Testing

Purpose: Verify that users can access only authorized resources and actions.

Examples:

- Customer accessing another customer's request.
- Professional accessing another professional's quotation.
- Customer accessing commission information.
- Unauthorized SignalR chat access.
- Admin-only endpoint access.

## 3.7 Performance Testing

Purpose: Evaluate application responsiveness and behavior under load.

Possible tool:

- k6.

Performance testing should be introduced after core workflows are stable.

# 4. Test Environments

| Environment | Purpose |
|---|---|
| Local Development | Developer testing and debugging |
| Test | Automated tests and integration testing |
| Staging | Production-like workflow verification |
| Production | Live application |

Rules:

- Never use real customer financial data in development tests.
- Keep secrets outside source control.
- Use separate database configurations.
- Do not run destructive tests against production.
- Use controlled test accounts for each role.

# 5. Test Data Strategy

Prepare test users:

| User | Role | Purpose |
|---|---|---|
| Customer A | Customer | Creates service requests |
| Customer B | Customer | Tests ownership restrictions |
| Professional A | Professional | Submits quotations |
| Professional B | Professional | Submits competing quotations |
| Professional C | Professional | Tests unrelated professional access |
| Admin A | Admin | Tests administrative functionality |

Prepare sample data:

- Active service categories.
- Inactive service categories.
- Multiple customer locations.
- Service requests.
- Multiple quotations per request.
- Inspection records.
- Negotiation offers.
- Booking connections.
- Appointment proposals.
- Payments.
- Commission records.
- Reviews.
- Notifications.
- Audit logs.

Test data must be reproducible.

# 6. Authentication and User Management Tests

| ID | Scenario | Expected result |
|---|---|---|
| AUTH-T01 | Register with valid details | Account created |
| AUTH-T02 | Register with an existing email | Registration rejected |
| AUTH-T03 | Register with invalid email | Validation error |
| AUTH-T04 | Login with valid credentials | Authentication succeeds |
| AUTH-T05 | Login with incorrect password | Authentication rejected |
| AUTH-T06 | Access protected endpoint without token | 401 response |
| AUTH-T07 | Access role-restricted endpoint | Access controlled by role |
| AUTH-T08 | Access another user's profile | Unauthorized access rejected |
| AUTH-T09 | Logout or invalidate authentication session according to implementation | Session/token behavior follows approved design |

Acceptance criteria:

- Registration and login work.
- Authentication state is maintained correctly.
- Protected APIs reject unauthenticated requests.
- Role-based authorization works.
- User ownership is validated by the backend.

# 7. Service Management Tests

| ID | Scenario | Expected result |
|---|---|---|
| SVC-T01 | Admin creates a category | Category created |
| SVC-T02 | Admin updates category | Category updated |
| SVC-T03 | Admin deactivates category | Category becomes inactive |
| SVC-T04 | Customer selects active category | Selection succeeds |
| SVC-T05 | Customer selects inactive category | Request rejected |
| SVC-T06 | Professional adds a supported service | Service association created |
| SVC-T07 | Professional modifies another professional's service | Access rejected |

Acceptance criteria:

- Categories are managed correctly.
- Professionals can manage only their own services.
- Inactive categories cannot be used for new requests.

# 8. Location Tests

| ID | Scenario | Expected result |
|---|---|---|
| LOC-T01 | Customer selects a valid location | Location saved |
| LOC-T02 | Customer provides invalid latitude | Validation error |
| LOC-T03 | Customer provides invalid longitude | Validation error |
| LOC-T04 | Customer references another customer's location | Access rejected |
| LOC-T05 | Professional accesses unauthorized customer location | Access rejected |
| LOC-T06 | Distance sorting uses selected coordinates | Correct sorting behavior |

Acceptance criteria:

- Location ownership is protected.
- Valid coordinates are stored.
- Distance calculations use the selected service location.
- No continuous GPS tracking is required.

# 9. Service Request Tests

| ID | Scenario | Expected result |
|---|---|---|
| REQ-T01 | Customer creates a valid request | Request created |
| REQ-T02 | Customer submits request without category | Rejected |
| REQ-T03 | Customer submits request without valid location | Rejected |
| REQ-T04 | Customer creates multiple requests in the same category | All valid requests created |
| REQ-T05 | Customer submits a similar request | Request allowed |
| REQ-T06 | Professional accesses unrelated request | Access follows approved discovery rules |
| REQ-T07 | Request has no quotation for seven days | Request automatically closes |
| REQ-T08 | Request has quotations | No-quotation expiry must not close it incorrectly |

Acceptance criteria:

- Customers can create independent requests.
- Duplicate detection does not block requests in MVP.
- Request expiry follows the confirmed seven-day rule.
- Request ownership is enforced.

# 10. Quotation Tests

| ID | Scenario | Expected result |
|---|---|---|
| QUO-T01 | Professional A submits quotation | Quotation created |
| QUO-T02 | Professional B submits quotation for the same request | Second quotation created |
| QUO-T03 | Professional submits quotation for closed request | Rejected |
| QUO-T04 | Professional submits zero quotation amount | Rejected |
| QUO-T05 | Professional modifies original quotation | Rejected |
| QUO-T06 | Customer views multiple quotations | All eligible quotations displayed |
| QUO-T07 | Customer rejects one quotation | Only that quotation is rejected |
| QUO-T08 | Customer accepts one quotation | Booking workflow initiated |
| QUO-T09 | Quotation reaches expiry | Acceptance blocked |
| QUO-T10 | Booking connection is cancelled | Associated quotation marked Cancelled |

Acceptance criteria:

- Multiple professionals can quote for the same request.
- Original quotations remain immutable.
- Rejection of one quotation does not remove other valid quotations.
- Expiry is enforced.
- Cancellation updates the correct quotation.

# 11. Inspection Workflow Tests

This is a critical test area because the inspection-fee and credit rules involve financial calculations.

## 11.1 Immediate acceptance

| ID | Scenario | Expected result |
|---|---|---|
| INS-T01 | Customer accepts immediately after inspection | Repair quotation amount payable |
| INS-T02 | Immediate acceptance with inspection fee configured | No separate inspection fee collected |

## 11.2 Decide Later

| ID | Scenario | Expected result |
|---|---|---|
| INS-T03 | Customer selects Decide Later | Inspection fee becomes payable |
| INS-T04 | Customer pays inspection fee | Payment recorded |
| INS-T05 | Customer accepts within seven days | 50% inspection credit applied |
| INS-T06 | Customer rejects after inspection | Inspection fee remains payable and process ends |
| INS-T07 | Customer accepts after seven days | Inspection credit not applied |

## 11.3 Calculation tests

Example:

Quotation = ₹5,000

Inspection fee = ₹500

Inspection credit = ₹250

Amount payable = ₹4,750

The calculation must be tested with:

- Whole-number amounts.
- Decimal amounts.
- Different inspection fees.
- Negotiated quotation amounts, after the relevant policy is approved.
- Reversed or corrected inspection-fee payments, after that policy is approved.

Acceptance criteria:

- Immediate acceptance does not charge a separate inspection fee.
- Decide Later requires inspection-fee payment.
- Rejection after inspection requires inspection-fee payment.
- Acceptance within seven days applies the correct 50% credit.
- Original quotation remains unchanged.

# 12. Negotiation Tests

| ID | Scenario | Expected result |
|---|---|---|
| NEG-T01 | Customer submits an offer | Offer recorded |
| NEG-T02 | Professional submits counteroffer | Offer recorded |
| NEG-T03 | Professional accepts customer offer | Mutual agreement recorded |
| NEG-T04 | Customer accepts professional offer | Mutual agreement recorded |
| NEG-T05 | Unrelated user attempts negotiation | Access rejected |
| NEG-T06 | Original quotation is checked after negotiation | Original amount unchanged |
| NEG-T07 | Negotiation history is opened | Complete offer history displayed |

Acceptance criteria:

- Negotiation history is preserved.
- Original quotation remains immutable.
- Final agreed amount is stored separately.
- Only the relevant customer and professional can negotiate.

# 13. Booking and Appointment Tests

| ID | Scenario | Expected result |
|---|---|---|
| BKG-T01 | Customer accepts eligible quotation | Booking connection created |
| BKG-T02 | Customer attempts second active booking for same request | Rejected |
| BKG-T03 | Two acceptance requests execute simultaneously | Only one active booking created |
| BKG-T04 | Booking connection is cancelled before appointment confirmation | Related quotation marked Cancelled |
| BKG-T05 | Other quotations exist after cancellation | Other eligible quotations remain available |
| BKG-T06 | Customer attempts cancellation after appointment confirmation | Rejected |
| APP-T01 | Professional proposes appointment slots | Slots recorded |
| APP-T02 | Customer selects an available slot | Selection recorded |
| APP-T03 | Customer selects an invalid slot | Rejected |
| APP-T04 | Customer attempts rescheduling | Not supported in MVP |

Acceptance criteria:

- Only one active booking connection exists per request.
- Booking and appointment lifecycles remain separate.
- Concurrency protection works.
- Confirmed appointments cannot be cancelled by the customer.
- Rescheduling is not available in MVP.

# 14. Chat and SignalR Tests

| ID | Scenario | Expected result |
|---|---|---|
| CHAT-T01 | Customer joins their booking chat | Access granted |
| CHAT-T02 | Professional joins their booking chat | Access granted |
| CHAT-T03 | Unrelated user joins booking chat | Access rejected |
| CHAT-T04 | Customer sends a message | Message delivered and persisted |
| CHAT-T05 | Professional sends a message | Message delivered and persisted |
| CHAT-T06 | Booking completes | Chat becomes read-only |
| CHAT-T07 | Booking is cancelled | Chat becomes read-only |
| CHAT-T08 | Client tries to join another booking's SignalR group | Access rejected |

Acceptance criteria:

- Messages are persisted.
- Authorized participants can communicate.
- Unauthorized users cannot join chat groups.
- Chat history remains readable after completion or cancellation.
- Sending new messages is disabled after closure.

# 15. Payment Tests

| ID | Scenario | Expected result |
|---|---|---|
| PAY-T01 | Valid cash payment recorded | Payment saved |
| PAY-T02 | Zero payment amount | Rejected |
| PAY-T03 | Negative payment amount | Rejected |
| PAY-T04 | Unsupported payment method | Rejected |
| PAY-T05 | Payment correction requested | Original payment preserved |
| PAY-T06 | Refund/reversal recorded | Separate adjustment created |
| PAY-T07 | Unauthorized user accesses payment | Access rejected |

Acceptance criteria:

- Cash is supported for MVP.
- Financial amounts are validated.
- Original payment records are preserved.
- Adjustments remain separately traceable.

# 16. Commission Tests

| ID | Scenario | Expected result |
|---|---|---|
| COM-T01 | Eligible transaction generates commission | Commission record created |
| COM-T02 | Commission rate is checked | 10% rate applied |
| COM-T03 | Customer accesses commission endpoint | Access rejected |
| COM-T04 | Professional accesses admin commission endpoint | Access rejected |
| COM-T05 | Admin accesses commission records | Access granted |
| COM-T06 | Admin records cash settlement | Settlement recorded |
| COM-T07 | Settlement allocation exceeds outstanding obligation | Rejected |
| COM-T08 | One settlement covers multiple obligations | Allocations recorded correctly, if approved |

Acceptance criteria:

- Commission rate is 10%.
- Commission is tracked for cash transactions.
- Commission information is admin-only.
- Cash settlement is recorded.
- Financial history is auditable.

# 17. Review Tests

| ID | Scenario | Expected result |
|---|---|---|
| REV-T01 | Eligible customer submits review | Review created |
| REV-T02 | Unrelated customer submits review | Rejected |
| REV-T03 | Customer submits duplicate review | Rejected |
| REV-T04 | Customer modifies submitted review | Rejected |

Acceptance criteria:

- Review ownership is enforced.
- Reviews are immutable.
- Duplicate reviews are prevented if the one-review-per-booking model is approved.

# 18. Notification Tests

| ID | Scenario | Expected result |
|---|---|---|
| NOT-T01 | New quotation submitted | Customer notified |
| NOT-T02 | Negotiation offer submitted | Other participant notified |
| NOT-T03 | Booking state changes | Relevant participants notified |
| NOT-T04 | Appointment reminder becomes due | Reminder generated |
| NOT-T05 | Notification delivery fails | Business transaction remains valid |
| NOT-T06 | Background job retries notification | No duplicate notification where idempotency is required |

Acceptance criteria:

- Important workflow notifications are generated.
- Notifications belong to the correct users.
- Notification failures do not corrupt business transactions.

# 19. Audit Log Tests

| ID | Scenario | Expected result |
|---|---|---|
| AUD-T01 | Admin performs important operation | Audit record created |
| AUD-T02 | Financial transaction is recorded | Audit record created |
| AUD-T03 | Audit record is retrieved | Correct actor and action displayed |
| AUD-T04 | Unauthorized user accesses audit logs | Access rejected |
| AUD-T05 | Audit record modification attempted | Modification prevented through normal application operations |

Acceptance criteria:

- Important administrative and financial actions are logged.
- Actor, action, and timestamp are captured.
- Audit records remain traceable.

# 20. Background Job Tests

Background processing is required for:

- Seven-day request expiry when no quotation exists.
- Seven-day quotation expiry.
- Inspection decision window.
- Appointment reminders.
- Booking-related timeout processing, after final rules are approved.

Test scenarios:

| ID | Scenario | Expected result |
|---|---|---|
| BG-T01 | Request reaches its expiry condition | Request automatically closes |
| BG-T02 | Quotation reaches expiry | Quotation expires |
| BG-T03 | Application restarts before a scheduled job | Due work is still processed |
| BG-T04 | Background job executes twice | No duplicate business operation |
| BG-T05 | Background job fails temporarily | Processing can recover |
| BG-T06 | Job processes an entity already updated | No invalid transition |

Acceptance criteria:

- Background work is restart-safe.
- Processing is idempotent.
- Durable timestamps are stored.
- Background failures are logged.
- Expiry operations do not incorrectly affect unrelated entities.

# 21. Database Testing

Test:

- Foreign-key relationships.
- Unique constraints.
- Filtered unique indexes.
- Decimal precision.
- UTC date/time handling.
- RowVersion concurrency.
- Transaction rollback.
- Cascade-delete behavior.
- Referential integrity.

Important database checks:

1. A request cannot reference an invalid customer.
2. A quotation cannot reference an invalid professional or request.
3. An inspection cannot reference an invalid quotation.
4. An appointment cannot reference an invalid booking connection.
5. A review cannot reference an invalid booking.
6. A commission settlement allocation cannot reference an invalid commission record.
7. Multiple active booking connections cannot exist for one request.
8. Financial records must preserve their relationships and history.

# 22. Frontend Testing

Test the following:

## Authentication

- Login form validation.
- Registration form validation.
- Authentication error messages.
- Protected route behavior.
- Role-based navigation.

## Customer

- Service browsing.
- Request creation.
- Location selection.
- Request details.
- Multiple quotation display.
- Quotation rejection.
- Inspection decisions.
- Negotiation interface.
- Appointment selection.
- Chat interface.

## Professional

- Professional profile.
- Service management.
- Request discovery.
- Quotation submission.
- Inspection management.
- Negotiation.
- Appointment proposals.
- Chat interface.

## Admin

- User management.
- Category management.
- Request monitoring.
- Payment management.
- Commission management.
- Audit log viewing.

Every screen must handle:

- Loading.
- Empty.
- Success.
- Error.
- Unauthorized.
- Read-only.
- Conflict.

# 23. End-to-End Acceptance Scenarios

These scenarios verify complete user journeys.

## E2E-01: Known-issue request

1. Customer logs in.
2. Customer selects a service.
3. Customer creates a known-issue request.
4. Two professionals submit quotations.
5. Customer compares quotations.
6. Customer rejects one.
7. Customer accepts the other.
8. Booking connection is created.
9. Appointment is scheduled.
10. Service is completed.
11. Cash payment is recorded.
12. Commission is generated and settled according to approved rules.
13. Customer submits a review.

Expected result: The entire workflow completes without violating business rules.

## E2E-02: Inspection with immediate acceptance

1. Customer creates an inspection-needed request.
2. Professional submits a response.
3. Inspection is performed.
4. Professional submits quotation.
5. Customer accepts immediately.
6. Only the quotation amount is payable.
7. Appointment is scheduled.
8. Service completion and financial workflow proceed.

Expected result: No separate inspection fee is collected.

## E2E-03: Inspection with Decide Later

1. Customer creates inspection-needed request.
2. Professional performs inspection.
3. Professional submits quotation.
4. Customer selects Decide Later.
5. Inspection fee is paid.
6. Customer accepts within seven days.
7. The correct 50% inspection credit is applied.
8. Booking workflow proceeds.

Expected result: The financial calculation is correct and original quotation remains unchanged.

## E2E-04: Multiple quotations and sequential selection

1. Customer creates one service request.
2. Multiple professionals submit quotations.
3. Customer rejects one quotation.
4. Other eligible quotations remain active.
5. Customer accepts another quotation.
6. One active BookingConnection is created.
7. If the booking connection is cancelled before appointment confirmation, its quotation is marked Cancelled.
8. Other eligible quotations remain available.
9. Customer can proceed with another professional according to the approved workflow.

Expected result: Multiple quotations are supported, while only one active professional-booking connection exists at a time.

## E2E-05: Unauthorized access

1. Customer A creates a request.
2. Customer B attempts to access it.
3. Professional C attempts to access an unrelated booking.
4. Customer attempts to access commission records.
5. Unauthorized user attempts to join a booking chat.

Expected result: All unauthorized operations are rejected.

# 24. Test Coverage Expectations

Suggested minimum targets:

| Test type | Target |
|---|---|
| Domain business logic | 80% line coverage |
| Application services | 75% line coverage |
| Critical financial calculations | 100% of defined calculation branches |
| Authorization rules | Every protected operation covered |
| API integration tests | Every implemented critical endpoint |
| Frontend components | Cover important interactions and validation |
| Critical end-to-end workflows | All defined core journeys pass |

Coverage percentages are indicators, not proof of correctness.

Critical business rules must be tested even when coverage targets are already met.

# 25. Definition of Done

A feature is considered complete only when:

- Requirements are understood.
- API contract is documented.
- Authorization is implemented.
- Business validation is implemented.
- Database changes are completed.
- Unit tests pass.
- Integration tests pass where applicable.
- Frontend functionality works.
- Error handling is implemented.
- Loading and empty states are implemented.
- Relevant audit requirements are satisfied.
- No critical security or financial defects remain.
- Documentation is updated.
- Changes are committed to version control.

# 26. Phase-wise Testing Plan

| Development phase | Required tests |
|---|---|
| Phase 0 – Project Foundation | Build, startup, health check, Swagger, database connectivity, frontend startup |
| Phase 1 – Authentication | Registration, login, JWT, roles, protected routes, ownership |
| Phase 2 – Service Management | Categories, professional services, profile authorization |
| Phase 3 – Service Requests | Request creation, location ownership, request lifecycle, expiry |
| Phase 4 – Quotations and Inspection | Multiple quotations, immutable quotations, inspection fee, credit calculation |
| Phase 5 – Negotiation and Booking | Offer history, final agreed amount, booking concurrency, appointments |
| Phase 6 – Communication and Financial Operations | SignalR, chat authorization, payments, commission, settlements, reviews |
| Phase 7 – Admin, Testing and Deployment | Admin authorization, audit logs, regression, security, performance, deployment |

Each phase must pass its own tests before the next phase begins.

# 27. Pending Testing Decisions

| ID | Decision | Status |
|---|---|---|
| TEST-001 | Final integration-test database strategy | Pending |
| TEST-002 | Whether to use SQL Server containers for automated testing | Pending |
| TEST-003 | Final frontend component testing conventions | Pending |
| TEST-004 | Performance targets and expected concurrent users | Pending |
| TEST-005 | Security testing scope | Pending |
| TEST-006 | CI/CD automated test execution | Pending |
| TEST-007 | Staging environment configuration | Pending |

# 28. Final Guideline

Testing must follow the development phase.

Do not wait until the entire ServiceHub application is built before testing.

For every phase:

1. Implement a small, defined scope.
2. Build the relevant unit tests.
3. Run integration tests.
4. Test APIs.
5. Test the frontend.
6. Verify authorization.
7. Verify database integrity.
8. Fix defects.
9. Commit the completed phase.
10. Move to the next phase only after acceptance criteria pass.

**Development status:** Documentation and design phase. Coding has not started.