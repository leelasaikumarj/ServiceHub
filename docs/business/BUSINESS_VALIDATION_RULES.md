# ServiceHub – Business Validation Rules

## Phase 3 implemented service request rules

The API enforces the request inputs and lifecycle: an active service and its active category
are required; descriptions are non-empty and at most 3000 characters; request type is
`KnownProblem` or `NeedsInspection`; the address is non-empty and at most 500 characters;
latitude and longitude must be within -90..90 and -180..180. The owner is the authenticated
customer profile resolved from `oid`, never a request field. Requests may repeat for the same
service. Cancellation is limited to owned Open, unexpired requests. The stored expiry is seven
days after creation. Location is a request-bound snapshot; saved-location ownership and
geocoding remain deferred. Expiry protections for quotations/active bookings must be added
when those workflows and relationships exist.

**Document:** Business Validation Rules  
**Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Project:** ServiceHub  
**Backend:** ASP.NET Core Web API  
**Database:** SQL Server  

---

# 1. Purpose

This document defines the business validations that must be enforced by the ServiceHub backend.

It specifies:

- What conditions must be satisfied before an operation is accepted.
- What operations must be rejected.
- Which layer should enforce each rule.
- Expected validation outcomes.
- Important test scenarios.

These rules must be implemented consistently across API endpoints, application services, domain logic, and database constraints.

## 1.1 Rule classification

Each rule is classified as:

- **Confirmed:** Directly supported by an approved business decision or previously confirmed workflow.
- **Proposed:** Recommended implementation behavior that requires approval.
- **Pending:** Cannot be finalized until a business decision is made.

Do not implement proposed or pending rules as final business requirements without approval.

---

# 2. User and Profile Validation

## 2.1 Registration

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| USR-001 | Email must be provided during registration. | Reject registration if missing. | Proposed |
| USR-002 | Email must have a valid format. | Reject invalid email addresses. | Proposed |
| USR-003 | Email must be unique. | Reject duplicate registrations. | Proposed |
| USR-004 | Password must satisfy configured security requirements. | Reject weak passwords. | Proposed |
| USR-005 | User role must be one of the supported roles. | Reject unsupported roles. | Proposed |
| USR-006 | A user cannot register with the Admin role through public registration. | Admin accounts must be provisioned through a controlled process. | Proposed |

## 2.2 Customer and Professional Profiles

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| USR-007 | Customer operations require a valid CustomerProfile. | Reject operations without the required profile. | Proposed |
| USR-008 | Professional operations require a valid ProfessionalProfile. | Reject operations without the required profile. | Proposed |
| USR-009 | Profile ownership must match the authenticated user. | Reject attempts to modify another user's profile. | Proposed |
| USR-010 | Professional services must belong to the authenticated professional. | Reject unauthorized modifications. | Proposed |
| USR-011 | One account may have both Customer and Professional profiles. | Profile creation and role behavior must support the approved model. | Pending |

**Important:** Whether one account can simultaneously operate as a customer and professional is a database and authorization decision that must be finalized before implementation.

---

# 3. Service Category and Professional Service Validation

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| SVC-001 | A service category must exist before it can be selected. | Reject invalid category IDs. | Proposed |
| SVC-002 | Inactive categories cannot be used for new requests. | Reject new requests for inactive categories. | Proposed |
| SVC-003 | A professional can offer only supported service categories. | Reject invalid service-category associations. | Proposed |
| SVC-004 | A professional cannot create duplicate service-category associations if the one-category-per-professional model is approved. | Reject duplicate associations. | Proposed |
| SVC-005 | Professional service details must belong to the authenticated professional. | Reject unauthorized changes. | Proposed |

---

# 4. Service Location Validation

ServiceHub uses customer-selected service locations.

The MVP uses OpenStreetMap-based location services and stores selected coordinates. Continuous customer GPS tracking is not part of the intended workflow.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| LOC-001 | A service request must reference a valid service location. | Reject invalid location references. | Proposed |
| LOC-002 | Latitude must be within -90 to +90. | Reject out-of-range values. | Proposed |
| LOC-003 | Longitude must be within -180 to +180. | Reject out-of-range values. | Proposed |
| LOC-004 | The selected location must belong to the customer creating the request. | Reject references to another customer's location. | Proposed |
| LOC-005 | A professional cannot modify a customer's saved location. | Reject unauthorized modifications. | Proposed |
| LOC-006 | Distance calculations must use the selected service location. | Do not substitute continuous GPS tracking. | Confirmed |
| LOC-007 | Straight-line distance may be used for MVP discovery. | Use the stored coordinates for distance calculations. | Confirmed |

**Implementation note:** Location ownership should be validated in the application layer. Consider database constraints where practical.

---

# 5. Service Request Validation

A customer can create independent requests, including multiple requests for the same category or similar issues.

MVP does not automatically detect, warn about, or block duplicate requests.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| REQ-001 | A service request must be created by an authenticated customer. | Reject unauthorized creation. | Proposed |
| REQ-002 | Service category must exist and be active. | Reject invalid categories. | Proposed |
| REQ-003 | Service location must be valid and owned by the customer. | Reject invalid or unauthorized locations. | Proposed |
| REQ-004 | Request description must be provided. | Reject missing descriptions. | Proposed |
| REQ-005 | Request must identify whether the customer knows the issue or requires inspection. | Reject missing or invalid workflow selection. | Proposed |
| REQ-006 | A customer may create multiple requests. | Allow independent requests. | Confirmed |
| REQ-007 | Similar or duplicate requests must not be automatically blocked in MVP. | Allow the request to be created. | Confirmed |
| REQ-008 | Each request must have its own identifier and lifecycle. | Maintain independent request records. | Confirmed |
| REQ-009 | If no quotation is submitted within seven days, the request must automatically close. | Close the request and notify the customer. | Confirmed |
| REQ-010 | Request expiry must not incorrectly close a request that has valid quotations. | Apply the seven-day no-quotation rule only. | Confirmed |

**Important:** The final status name for an automatically closed request (`Closed` or `Expired`) is pending.

---

# 6. Professional Request Discovery Validation

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| DIS-001 | Only authenticated professionals may access professional request discovery. | Reject unauthorized access. | Proposed |
| DIS-002 | Professionals should see requests relevant to their service categories. | Exclude unrelated categories. | Proposed |
| DIS-003 | Closed or expired requests must not accept new quotations. | Reject quotation submission. | Confirmed |
| DIS-004 | A professional must not submit a quotation for an unauthorized or unavailable request. | Reject the operation. | Proposed |
| DIS-005 | Distance sorting must use the customer's selected service location. | Sort using stored coordinates. | Confirmed |

The exact request distribution radius and location-based broadcasting mechanism remain outside the finalized MVP rules.

---

# 7. Quotation Validation

Multiple professionals may submit quotations for the same service request.

The customer evaluates the available quotations and proceeds with one professional at a time.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| QUO-001 | Only an authenticated professional may submit a quotation. | Reject unauthorized submission. | Proposed |
| QUO-002 | The quotation must reference an existing service request. | Reject invalid request IDs. | Proposed |
| QUO-003 | The request must be eligible to receive quotations. | Reject submissions for closed or unavailable requests. | Confirmed |
| QUO-004 | The quotation must belong to the professional submitting it. | Reject ownership mismatch. | Proposed |
| QUO-005 | Quotation amount must be greater than zero. | Reject zero or negative amounts. | Proposed |
| QUO-006 | The original quotation must remain immutable after submission. | Reject direct modification of the original quotation. | Confirmed |
| QUO-007 | Negotiation must not overwrite the original quotation. | Preserve the original amount and offer history. | Confirmed |
| QUO-008 | The final mutually agreed amount must be stored separately. | Maintain original and agreed amounts independently. | Confirmed |
| QUO-009 | A quotation expires at the earlier of seven-day expiry or service completion. | Prevent acceptance after expiry. | Confirmed |
| QUO-010 | A cancelled booking connection must result in the associated quotation being marked Cancelled, not Rejected. | Update the quotation according to the cancellation workflow. | Confirmed |
| QUO-011 | The same professional's duplicate quotation for one request must be prevented if the one-original-quotation model is approved. | Reject duplicate original quotations. | Proposed |

### Phase 4 enforced rules

- The request must be Open and unexpired.
- The active ProfessionalProfile must be associated with the request's active service through an
  active ProfessionalServices record.
- The professional cannot submit against a request owned by the same Identity user.
- The professional cannot submit a second original quotation for the same request.
- SQL Server uniqueness and serializable application transactions prevent concurrent duplicates.
- The original amount is immutable. Only `Submitted`, `Expired`, `Cancelled`, and `Rejected`
  quotation statuses are defined for this phase.
- Quotation expiry is the earlier of submission plus seven days and the request expiry timestamp.
  Completion-based expiry remains deferred until service completion exists.

**Important:** Whether a professional can submit a replacement quotation after an earlier quotation is rejected or cancelled requires final lifecycle approval.

---

# 8. Inspection Validation

Inspection applies when the customer does not know the exact issue and requires a professional to inspect it.

## 8.1 Inspection amount rules

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| INS-001 | An inspection must be associated with a valid quotation and booking workflow. | Reject invalid associations. | Proposed |
| INS-002 | Inspection fee must not be collected when the customer immediately accepts the quotation. | Collect the quoted repair amount only. | Confirmed |
| INS-003 | Inspection fee must be collected when the customer chooses Decide Later. | Record the inspection-fee payment. | Confirmed |
| INS-004 | Inspection fee must be collected when the customer rejects after inspection. | Record the inspection-fee payment. | Confirmed |
| INS-005 | If the customer accepts within seven days after paying the inspection fee, the customer pays the quotation amount minus 50% of the inspection fee already paid. | Apply the confirmed inspection credit calculation. | Confirmed |
| INS-006 | If the customer rejects after inspection, the process ends after the inspection fee is paid. | Do not create a repair booking from that rejected decision. | Confirmed |
| INS-007 | The original quotation must remain unchanged when applying inspection credit. | Store the credit separately in the financial calculation. | Confirmed |
| INS-008 | The inspection decision must be made within the seven-day acceptance window for the credit to apply. | Do not apply the credit after the eligibility window. | Confirmed |

## 8.2 Inspection credit calculation

Let:

- `Q` = final applicable quotation amount.
- `F` = inspection fee already paid.
- `C` = inspection credit.
- `P` = amount payable for the repair.

Calculation:

`C = 50% × F`

`P = Q - C`

Example:

- Quotation amount: ₹5,000
- Inspection fee already paid: ₹500
- Inspection credit: ₹250
- Repair amount payable: ₹4,750

The original quotation must remain unchanged.

**Pending:** Define behavior if the inspection credit exceeds the quotation amount, if the inspection fee is corrected or reversed, or if the quotation is negotiated after inspection.

---

# 9. Negotiation Validation

Negotiation is permitted in MVP until both parties reach mutual agreement.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| NEG-001 | Only the customer and professional associated with the quotation may negotiate. | Reject third-party access. | Confirmed |
| NEG-002 | Negotiation must reference a valid quotation. | Reject invalid quotation references. | Proposed |
| NEG-003 | Negotiation is permitted only while the quotation is eligible for negotiation. | Reject offers after the relevant workflow becomes terminal. | Proposed |
| NEG-004 | Offer amount must be greater than zero. | Reject invalid amounts. | Proposed |
| NEG-005 | Original quotation must not be overwritten. | Preserve the original quotation. | Confirmed |
| NEG-006 | Each negotiation offer must be stored as a separate record. | Maintain offer history. | Confirmed |
| NEG-007 | Final agreed amount must be recorded separately. | Use the mutually agreed amount for subsequent booking and financial calculations. | Confirmed |

**Pending:** Exact offer statuses, offer expiry, and the behavior when both parties submit offers concurrently must be finalized.

---

# 10. Booking Connection Validation

A BookingConnection represents the customer's selection of a professional for a specific request.

It is separate from the ServiceRequest, Quotation, and Appointment entities.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| BKG-001 | A booking connection must reference a valid service request and quotation. | Reject invalid references. | Proposed |
| BKG-002 | The quotation must belong to the referenced service request. | Reject mismatched relationships. | Proposed |
| BKG-003 | The customer must own the service request. | Reject unauthorized booking creation. | Proposed |
| BKG-004 | Only one active booking connection may exist for a service request at a time. | Reject concurrent active connections. | Confirmed |
| BKG-005 | A customer may evaluate other quotations after rejecting the current quotation. | Keep other eligible quotations available. | Confirmed |
| BKG-006 | If a booking connection is cancelled before appointment confirmation, other eligible quotations must remain available. | Do not cancel the entire request automatically. | Confirmed |
| BKG-007 | Cancelling a booking connection must not automatically cancel the service request. | Preserve request lifecycle independently. | Confirmed |
| BKG-008 | Once an appointment is confirmed, the customer cannot cancel it in MVP. | Reject customer cancellation. | Confirmed |
| BKG-009 | Booking creation must be protected against concurrent requests. | Use transactions and concurrency protection. | Proposed |

**Implementation requirement:** Enforce the one-active-booking rule at the database level where possible, using a filtered unique index after the active statuses are approved.

**Pending:** Exact BookingConnection statuses, who can cancel before appointment confirmation, and timeout behavior.

---

# 11. Appointment Validation

Appointments represent the agreed service schedule for a booking connection.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| APP-001 | An appointment must belong to a valid BookingConnection. | Reject invalid associations. | Proposed |
| APP-002 | Appointment proposals must be submitted by the relevant professional. | Reject unauthorized proposals. | Proposed |
| APP-003 | The customer must select an available proposed slot. | Reject invalid selections. | Proposed |
| APP-004 | Appointment confirmation must be associated with the correct booking connection. | Reject mismatched references. | Proposed |
| APP-005 | One appointment per booking connection is the proposed MVP model. | Prevent multiple appointment records for one booking. | Proposed |
| APP-006 | Confirmed appointments cannot be cancelled by the customer in MVP. | Reject customer cancellation. | Confirmed |
| APP-007 | Rescheduling is not part of MVP. | Do not expose rescheduling workflow. | Confirmed |

**Pending:** Exact appointment status transitions, no-show behavior, completion responsibility, and the one-hour reminder/three-hour timeout trigger.

---

# 12. Chat Validation

Chat is associated with a booking connection.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| CHAT-001 | Only the customer and professional associated with the booking may access its chat. | Reject other users. | Confirmed |
| CHAT-002 | Chat messages must be associated with a valid booking connection. | Reject invalid references. | Proposed |
| CHAT-003 | Messages may be sent only while the chat is active. | Reject messages after chat closure. | Proposed |
| CHAT-004 | Chat history becomes read-only after booking completion or cancellation. | Allow viewing but reject new messages. | Confirmed |
| CHAT-005 | SignalR group membership must be authorized by the backend. | Do not trust client-provided group identifiers. | Proposed |
| CHAT-006 | Message sender identity must come from the authenticated user. | Do not trust sender IDs supplied by the client. | Proposed |

**Pending:** Exact event that activates chat and whether chat is available during negotiation before a BookingConnection exists.

---

# 13. Payment Validation

MVP uses cash payments.

The system records payment information; it does not automatically collect cash from customers.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| PAY-001 | Payment must be associated with a valid business transaction. | Reject invalid references. | Proposed |
| PAY-002 | Payment amount must be greater than zero. | Reject zero or negative amounts. | Proposed |
| PAY-003 | Payment method must be Cash for the MVP. | Reject unsupported payment methods. | Confirmed |
| PAY-004 | Payment records must preserve the original transaction details. | Do not overwrite original financial records. | Confirmed |
| PAY-005 | Payment correction must be recorded through a separate adjustment record. | Preserve original payment history. | Proposed |
| PAY-006 | Refunds and reversals must be handled through separate records. | Do not erase or silently modify the original payment. | Proposed |
| PAY-007 | Payment ownership and transaction relationship must be validated. | Reject unauthorized or mismatched records. | Proposed |

**Pending:** Exact event when customer cash payment is recorded, who confirms payment, and whether payment is recorded by the professional, customer, or admin.

---

# 14. Commission Validation

ServiceHub tracks a 10% commission for cash transactions.

Professionals settle commission with ServiceHub in cash. There is no automatic collection in MVP.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| COM-001 | Commission rate must be 10%. | Calculate according to the confirmed rate. | Confirmed |
| COM-002 | Commission must be tracked for cash payments. | Create the relevant commission record. | Confirmed |
| COM-003 | Commission is settled by the professional in cash. | Record the settlement. | Confirmed |
| COM-004 | Commission collection must not be represented as automatic payment processing. | Do not integrate automatic collection in MVP. | Confirmed |
| COM-005 | Commission information must be visible only to authorized administrators. | Reject unauthorized access. | Confirmed |
| COM-006 | Commission records must be auditable. | Preserve financial history. | Confirmed |
| COM-007 | Commission calculation must use the approved commission base. | Apply the finalized calculation rule. | Pending |
| COM-008 | A settlement must not exceed the outstanding commission obligation. | Reject over-allocation. | Proposed |
| COM-009 | Settlement allocations must reference valid commission records. | Reject invalid allocations. | Proposed |

**Pending:** Whether the commission base excludes inspection fees, whether partial settlements are permitted, and the exact commission-generation trigger.

---

# 15. Review and Rating Validation

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| REV-001 | Only the customer associated with the booking may submit its review. | Reject unauthorized submissions. | Confirmed |
| REV-002 | Review must reference a valid booking connection. | Reject invalid references. | Proposed |
| REV-003 | A review must be submitted only when the booking is eligible for review. | Reject reviews for ineligible bookings. | Proposed |
| REV-004 | Reviews and ratings are immutable after submission. | Reject modifications. | Confirmed |
| REV-005 | Duplicate reviews for the same booking must be prevented. | Reject duplicate submissions. | Proposed |

**Pending:** Exact review eligibility trigger and rating scale.

---

# 16. Notification Validation

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| NOT-001 | A notification must have a valid recipient. | Reject invalid recipients. | Proposed |
| NOT-002 | Users must not access another user's private notifications. | Reject unauthorized access. | Proposed |
| NOT-003 | Notifications must be generated for relevant workflow events. | Trigger the appropriate notification. | Proposed |
| NOT-004 | Notification delivery failure must not corrupt the underlying business transaction. | Preserve the transaction and retry delivery where appropriate. | Proposed |
| NOT-005 | Background notification processing must avoid duplicate delivery where practical. | Use idempotent processing. | Proposed |

---

# 17. Audit Validation

Important administrative and financial operations must be auditable.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| AUD-001 | Important administrative actions must be logged. | Create an audit record. | Confirmed |
| AUD-002 | Important financial actions must be logged. | Create an audit record. | Confirmed |
| AUD-003 | Audit records must identify who performed the action. | Store the actor identity. | Confirmed |
| AUD-004 | Audit records must identify what action occurred. | Store action details. | Confirmed |
| AUD-005 | Audit records must include the relevant timestamp. | Store timestamps in UTC. | Proposed |
| AUD-006 | Audit history must not be silently overwritten. | Preserve historical records. | Proposed |

---

# 18. Concurrency and Transaction Validation

These are implementation-level safeguards required to preserve business rules under simultaneous requests.

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| CON-001 | Two simultaneous quotation acceptances must not create two active booking connections for the same request. | Allow only one transaction to succeed. | Proposed |
| CON-002 | Two simultaneous appointment-slot selections must not create conflicting confirmations. | Reject or resolve the conflicting transaction. | Proposed |
| CON-003 | Concurrent negotiation offers must preserve the complete offer history. | Do not overwrite another offer. | Proposed |
| CON-004 | Financial records must be written transactionally. | Avoid partially completed financial operations. | Proposed |
| CON-005 | Background jobs must be idempotent. | Reprocessing must not duplicate financial or lifecycle operations. | Proposed |
| CON-006 | Background processing must use persisted timestamps and survive application restarts. | Do not depend only on in-memory timers. | Proposed |
| CON-007 | Important state changes must verify the current entity status before updating it. | Reject invalid or stale transitions. | Proposed |

---

# 19. Security and Ownership Validation

| ID | Validation rule | Expected behavior | Status |
|---|---|---|---|
| SEC-001 | Every protected endpoint must require authentication. | Return 401 when unauthenticated. | Proposed |
| SEC-002 | Every protected operation must verify the required role and permissions. | Return 403 when unauthorized. | Proposed |
| SEC-003 | Resource ownership must be checked on the server. | Reject unauthorized access. | Proposed |
| SEC-004 | Sensitive fields must not be exposed to unrelated users. | Return only permitted fields. | Proposed |
| SEC-005 | Admin-only commission information must not be exposed to customers or professionals unless explicitly approved. | Reject unauthorized access. | Confirmed |
| SEC-006 | Client-provided role, owner ID, or financial status must not be trusted. | Derive sensitive values from authenticated identity and server-side business logic. | Proposed |
| SEC-007 | SignalR connections must verify user authorization before joining booking chat groups. | Reject unauthorized group membership. | Proposed |

---

# 20. Validation Error Response Standard

All validation failures should follow a consistent API response structure.

Example:

```json
{
  "success": false,
  "message": "The requested operation cannot be completed.",
  "errors": [
    {
      "code": "ACTIVE_BOOKING_EXISTS",
      "field": "serviceRequestId",
      "message": "An active booking connection already exists for this request."
    }
  ]
}
```

Suggested HTTP status codes:

| Status | Usage |
|---|---|
| 400 Bad Request | Invalid input or validation failure |
| 401 Unauthorized | Missing or invalid authentication |
| 403 Forbidden | Authenticated user lacks permission |
| 404 Not Found | Resource does not exist or is intentionally hidden |
| 409 Conflict | Business-state or concurrency conflict |
| 422 Unprocessable Entity | Optional convention for semantically invalid operations |
| 500 Internal Server Error | Unexpected server failure |

The API specification must use one consistent convention for 400 and 422 responses.

---

# 21. Validation Implementation Responsibilities

| Layer | Responsibility |
|---|---|
| React frontend | Basic input validation and user feedback |
| API layer | Request format, required fields, authentication |
| Application layer | Workflow validation, ownership checks, business use cases |
| Domain layer | Core business invariants and valid state transitions |
| Infrastructure layer | Persistence, database constraints, transaction handling |
| Database | Unique constraints, foreign keys, indexes, concurrency support |

**Important:** Frontend validation is for usability. It must never replace backend validation.

---

# 22. Required Test Scenarios

The following scenarios must be included in automated testing.

## 22.1 Service requests

- Customer creates a valid request.
- Customer attempts to create a request with an invalid category.
- Customer attempts to reference another customer's location.
- Customer creates multiple requests in the same category.
- Similar requests are allowed.
- Request without quotations automatically closes after seven days.
- Request with valid quotations is not incorrectly closed by the no-quotation expiry rule.

## 22.2 Quotations

- Multiple professionals submit quotations for one request.
- A professional submits a quotation for a closed request.
- A professional attempts to modify an original quotation.
- A quotation expires after its applicable validity period.
- A cancelled booking connection updates its associated quotation to Cancelled.
- Other eligible quotations remain available after a customer rejects one.

## 22.3 Inspection

- Customer immediately accepts and pays only the quotation amount.
- Customer chooses Decide Later and pays the inspection fee.
- Customer rejects after inspection and pays the inspection fee.
- Customer accepts within seven days and receives the correct 50% inspection-fee credit.
- Customer attempts to use the credit after the seven-day period.
- Original quotation remains unchanged.

## 22.4 Booking

- Customer accepts one quotation.
- Customer attempts to create a second active booking for the same request.
- Two simultaneous acceptance requests are submitted.
- Booking connection is cancelled before appointment confirmation.
- Other eligible quotations remain available.
- Customer attempts to cancel after appointment confirmation.

## 22.5 Chat

- Customer accesses their own booking chat.
- Professional accesses their own booking chat.
- Unrelated user attempts to access the chat.
- Message is sent after booking completion.
- Message is sent after booking cancellation.
- Unauthorized SignalR group access is attempted.

## 22.6 Financial operations

- Cash payment is recorded.
- Invalid payment amount is rejected.
- Commission is calculated using the approved base.
- Commission is visible to administrators only.
- Professional cash settlement is recorded.
- Duplicate settlement allocation is prevented.
- Financial correction preserves the original transaction.

## 22.7 Reviews and audit

- Eligible customer submits a review.
- Unrelated customer attempts to submit a review for another booking.
- Customer attempts to modify an existing review.
- Important financial action creates an audit record.
- Important administrative action creates an audit record.

---

# 23. Pending Business Validation Decisions

The following items must be resolved before the corresponding functionality is finalized.

| ID | Pending decision | Related area |
|---|---|---|
| PEND-01 | Can one account have both Customer and Professional profiles? | Identity |
| PEND-02 | Can a professional submit a new quotation after an earlier quotation is rejected or cancelled? | Quotations |
| PEND-03 | What are the exact BookingConnection statuses? | Booking |
| PEND-04 | Who can cancel a booking connection before appointment confirmation? | Booking |
| PEND-05 | What happens when the booking confirmation timeout is reached? | Booking |
| PEND-06 | What event starts the one-hour reminder and three-hour timeout? | Appointment |
| PEND-07 | Who records service completion? | Appointment |
| PEND-08 | What is the exact NoShow workflow? | Appointment |
| PEND-09 | Who confirms that cash payment has been received? | Payments |
| PEND-10 | At what exact point is commission generated? | Commission |
| PEND-11 | What is the commission calculation base? | Commission |
| PEND-12 | Are partial commission settlements allowed? | Commission |
| PEND-13 | What is the exact chat activation point? | Chat |
| PEND-14 | What is the final status for requests automatically closed after seven days? | Service Requests |
| PEND-15 | What is the exact inspection record creation point? | Inspection |
| PEND-16 | How should an inspection credit be handled if the quotation is negotiated? | Inspection |
| PEND-17 | What happens when an inspection-fee payment is reversed? | Payments |
| PEND-18 | What is the approved review eligibility trigger and rating scale? | Reviews |
| PEND-19 | What information about customers becomes visible to professionals after booking? | Authorization |
| PEND-20 | What is the professional verification requirement before accepting work? | Professional Profiles |

---

# 24. Final Development Guideline

Before implementing a business operation:

1. Identify the applicable validation rule IDs.
2. Verify whether each rule is confirmed, proposed, or pending.
3. Implement backend validation.
4. Add database constraints where appropriate.
5. Add automated tests for valid and invalid operations.
6. Verify authorization and ownership.
7. Verify that failed operations do not leave partial database changes.
8. Record important financial and administrative actions in audit logs.

Do not silently convert pending decisions into implementation assumptions.

**Next documentation task:** UI/UX Flow Specification.

**Development status:** Documentation and design phase. Coding has not started.