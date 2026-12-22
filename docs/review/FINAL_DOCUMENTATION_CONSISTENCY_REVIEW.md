# ServiceHub – Final Documentation Consistency Review

**Version:** 1.0  
**Status:** Review Findings – Approval Required  
**Project:** ServiceHub MVP  
**Purpose:** Identify inconsistencies, unresolved decisions, and implementation risks across project documentation.

---

# 1. Review Objective

This document records the consistency review of the ServiceHub requirements and technical documentation.

The review covers:

1. Business requirements.
2. Software requirements.
3. System architecture.
4. Database design.
5. API specification.
6. API workflow specification.
7. Authorization matrix.
8. Entity status matrix.
9. Business validation rules.
10. UI/UX specification.
11. Testing strategy.
12. Copilot development plan.

The purpose is to prevent conflicting requirements from reaching implementation.

# 2. Overall Review Result

The documentation provides a strong foundation for development.

However, the following items need attention before their corresponding features are implemented:

- Inspection fee and inspection credit calculation.
- Request expiry behavior.
- Booking timeout.
- Commission calculation base.
- Customer and professional review workflows.
- Professional earnings visibility.
- Professional inspection fee configuration.
- Account/profile structure.
- Backend project naming.
- Chat activation.
- Appointment confirmation.
- Payment confirmation.
- Booking and appointment lifecycle separation.

These must be tracked as explicit decisions.

# 3. Critical Consistency Findings

## CR-01: Inspection Credit and Commission Calculation

**Priority:** Critical

### Existing requirements

BD-01 establishes:

- Immediate acceptance means only the quotation amount is payable.
- Decide Later requires inspection-fee payment.
- Acceptance within seven days gives a 50% inspection-fee credit.
- Rejection after inspection requires inspection-fee payment.

The earlier project master requirements also discuss commission calculation using the final payable service amount after an eligible inspection credit.

A later database recommendation proposed calculating commission on the final agreed service amount while excluding inspection fees.

These approaches can produce different commission amounts.

### Required action

Approve one commission formula before implementing the financial module.

The system must separately store:

- Original quotation amount.
- Final negotiated service amount.
- Inspection fee.
- Inspection credit.
- Customer payable amount.
- Commission calculation base.
- Commission amount.

Do not use one generic amount field for all these values.

**Status:** Pending final financial decision.

## CR-02: Service Request Seven-Day Expiry

**Priority:** Critical

### Existing requirements

BD-04 states that a request with no quotation remains active for seven days and then automatically closes.

Some earlier master requirements describe a general seven-day request expiry.

These descriptions are not equivalent.

### Recommended interpretation

For MVP:

- A request with no quotation after seven days is automatically closed.
- A request with valid quotations must not be closed merely because seven days have passed.
- A request with an active booking connection must not be closed by the no-quotation expiry job.
- Closed requests remain available in history.
- Records are never deleted merely because a request closes.

### Required action

Update the SRS, status matrix, database design, API workflow, and tests to use the approved no-quotation expiry rule consistently.

**Status:** Business rule confirmed; documentation alignment required.

## CR-03: Booking Timeout and Scheduling

**Priority:** Critical

### Existing requirements

Earlier project requirements describe:

- A one-hour reminder.
- A three-hour timeout.
- Cancellation of the booking connection if no response is received.

The later workflow documentation correctly records the trigger and timeout behavior as pending.

### Required action

Before implementing timeout processing, confirm:

1. Which event starts the timer?
2. Who must respond?
3. Does the one-hour reminder go to the customer, professional, or both?
4. What exact event occurs after three hours?
5. Does the BookingConnection become Cancelled?
6. Does the associated quotation become Cancelled?
7. Do other eligible quotations remain available?

Do not implement these timers until the answers are approved.

**Status:** Pending.

## CR-04: One-Way Versus Two-Way Reviews

**Priority:** High

### Existing requirements

Earlier project requirements describe two-way ratings:

- Customer rates professional after work completion.
- Professional rates customer after cash payment confirmation.

The later UI/UX and workflow documents primarily describe customer reviews of professionals.

BD-13 establishes that submitted reviews are immutable, but does not by itself settle whether the MVP supports one-way or two-way reviews.

### Required action

Confirm whether MVP supports:

- Customer-to-professional reviews only; or
- Both customer-to-professional and professional-to-customer reviews.

If two-way reviews are approved, the database, authorization matrix, API specification, UI, and tests must support both directions.

**Status:** Pending.

## CR-05: Professional Earnings and Commission Visibility

**Priority:** High

### Existing requirements

Earlier master requirements include professional earnings and commission information.

The later authorization and UI/UX documents restrict commission information to admins unless professional visibility is approved.

### Required action

Separate these concepts:

- Professional service/payment history.
- Professional earnings summary.
- Platform commission obligation.
- Commission settlement status.

Confirm which information professionals may view.

Commission information remains admin-only until an explicit decision changes that rule.

**Status:** Pending.

## CR-06: Professional Inspection Fee Configuration

**Priority:** High

### Existing requirements

The earlier master requirements specify:

- Each professional can register multiple services.
- Each registered service has an inspection fee.
- Different services may have different inspection fees.
- The customer should see the applicable inspection fee before proceeding.

The later database design includes ProfessionalServices, but the UI and validation documents do not consistently describe the mandatory per-service inspection-fee configuration.

### Required action

Align the following documents:

- SRS.
- Database ERD and data dictionary.
- API specification.
- UI/UX specification.
- Business validation rules.
- Testing strategy.

The inspection fee should be associated with the relevant professional service listing, subject to the final approved model.

**Status:** Requirement from master requirements; alignment required.

## CR-07: Professional Verification

**Priority:** Medium

### Existing requirements

The master requirements state that professional registration should not require mandatory admin approval before receiving requests.

Some later documents include professional verification as a pending workflow.

### Required action

Make the MVP rule explicit:

- Professional registration must not be blocked by mandatory admin approval.
- Any optional verification or trust indicator must not accidentally become an activation requirement.

**Status:** Registration rule confirmed in master requirements; verification details pending.

## CR-08: Customer Contact Information Visibility

**Priority:** High

### Existing requirements

Earlier requirements restrict customer details before appointment confirmation.

The later authorization matrix contains pending questions about customer contact visibility after booking.

### Required action

Define exactly which information is visible at each stage:

- Before quotation.
- During negotiation.
- After booking connection creation.
- After appointment confirmation.
- After service completion.

Do not expose phone numbers or full address information by default before the approved disclosure point.

**Status:** Pending.

# 4. Architecture Consistency Findings

## CR-09: Backend Project Naming

**Priority:** Medium

Earlier project structure proposed:

- ServiceHub.API
- ServiceHub.Business
- ServiceHub.Domain
- ServiceHub.Infrastructure

The later architecture and Copilot guide use:

- ServiceHub.API
- ServiceHub.Application
- ServiceHub.Domain
- ServiceHub.Infrastructure

### Recommendation

Use `ServiceHub.Application`.

Reason:

It clearly communicates the application use-case and workflow layer and fits the proposed architecture.

However, confirm the name before creating the solution.

Do not create both Business and Application projects.

**Status:** Recommended; final approval required.

## CR-10: Architecture Style

**Priority:** High

The project master requirements favor a pragmatic layered architecture and explicitly avoid unnecessary strict Clean Architecture complexity.

The later architecture describes a modular monolith with layered separation.

These are compatible if implemented pragmatically.

### Required action

Use:

- Modular monolith.
- Pragmatic layered architecture.
- Four backend projects.
- Feature-oriented organization within layers.
- No microservices for MVP.

Do not introduce unnecessary abstractions, repositories, factories, mediators, or additional projects without a clear reason.

**Status:** Architecture direction aligned; implementation conventions must remain consistent.

## CR-11: Database Relationship Integrity

**Priority:** High

The database design must ensure:

- A quotation belongs to the correct service request.
- A BookingConnection references a quotation belonging to that request.
- A service location belongs to the customer who creates the request.
- An inspection belongs to the correct quotation.
- An appointment belongs to the correct booking.
- Financial adjustments preserve original transaction history.
- Settlement allocations reference valid commission records.

Where SQL Server constraints cannot express the complete business rule, enforce it in application services and test it.

**Status:** Design review required before migrations.

# 5. Business Workflow Consistency Findings

## CR-12: Quotation Acceptance and Booking Creation

The API specification contains both:

- `POST /quotations/{id}/accept`
- A separate booking creation endpoint.

This creates a risk of duplicate booking creation paths.

### Recommendation

Use quotation acceptance as the canonical operation.

The backend should:

1. Validate the quotation.
2. Validate request ownership.
3. Validate quotation eligibility.
4. Check for an existing active BookingConnection.
5. Create the BookingConnection transactionally.
6. Update the quotation workflow.
7. Return the created booking reference.

Avoid a second endpoint that independently creates the same booking relationship.

**Status:** Recommended.

## CR-13: BookingConnection and Appointment Separation

The following concepts must remain separate:

- ServiceRequest.
- Quotation.
- BookingConnection.
- Appointment.

A BookingConnection represents the selected professional relationship.

An Appointment represents the schedule.

Do not use appointment status as a replacement for booking status.

**Status:** Required architectural rule.

## CR-14: Remaining Quotations After Booking Cancellation

The approved workflow requires:

- Cancelled booking connection.
- Associated quotation marked Cancelled.
- Other eligible quotations remain available.
- Original request remains available.

The status matrix and workflow must permit these transitions.

**Status:** Confirmed; ensure implementation tests cover it.

## CR-15: Chat Activation

Chat history must become read-only after booking completion or cancellation.

However, the exact point at which chat becomes available is still unresolved.

### Required action

Approve whether chat begins:

- After quotation acceptance.
- After booking connection creation.
- After appointment confirmation.

Do not assume that negotiation chat and booking chat are the same feature.

**Status:** Pending.

# 6. Database Consistency Findings

Before the first business-module migration, review:

1. Whether one account can have both Customer and Professional profiles.
2. Whether ServiceLocations should be a single ownership model or separate customer/professional location structures.
3. How Payments represent repair payments and inspection-fee payments.
4. How inspection credit is represented.
5. How BookingConnection active statuses are defined.
6. Whether one InspectionRecord per Quotation is sufficient.
7. Whether one Appointment per BookingConnection is final.
8. Whether two-way reviews are supported.
9. Whether CommissionRecords use final agreed amount or another approved base.
10. How settlement allocations preserve outstanding balances.

Do not generate final EF Core migrations until the relevant decisions are approved.

# 7. Documentation Alignment Checklist

| Document | Required action |
|---|---|
| SRS | Align inspection, expiry, commission, review, and booking rules |
| System Architecture | Confirm pragmatic layered architecture and project names |
| Database Design | Finalize relationships and financial entities |
| API Specification | Align endpoint behavior with canonical workflows |
| API Workflow Specification | Resolve scheduling, timeout, chat, and completion behavior |
| API Authorization Matrix | Align contact and financial visibility |
| Entity Status Matrix | Align request and quotation transitions |
| Business Validation Rules | Include per-service inspection fee and final financial rules |
| UI/UX Specification | Include professional inspection fee setup and approved review flows |
| Testing Strategy | Add tests for all approved final decisions |
| Copilot Development Guide | Follow the approved architecture and phase boundaries |

# 8. Implementation Blockers

The following decisions should be resolved before implementing the relevant modules.

| ID | Decision | Required before |
|---|---|---|
| BLOCK-01 | Customer and Professional profile relationship | Phase 1 |
| BLOCK-02 | Professional inspection fee per service | Phase 2 |
| BLOCK-03 | Location ownership model | Phase 2/3 |
| BLOCK-04 | Request expiry condition | Phase 3 |
| BLOCK-05 | Quotation acceptance behavior | Phase 4/5 |
| BLOCK-06 | Inspection credit and commission base | Phase 4/6 |
| BLOCK-07 | Booking timeout trigger and outcome | Phase 5 |
| BLOCK-08 | Appointment confirmation workflow | Phase 5 |
| BLOCK-09 | Chat activation | Phase 6 |
| BLOCK-10 | Cash payment confirmation actor | Phase 6 |
| BLOCK-11 | One-way or two-way reviews | Phase 6 |
| BLOCK-12 | Professional financial information visibility | Phase 6 |

# 9. Final Review Outcome

The ServiceHub documentation is sufficiently developed to begin controlled project scaffolding after the Phase 0 technical decisions are approved.

However, the entire business system is not yet ready for unrestricted implementation.

Use the following approach:

- Approve the project structure and technology versions before Phase 0.
- Resolve identity/profile decisions before finalizing Phase 1.
- Resolve professional service and inspection-fee structure before Phase 2.
- Resolve request and location rules before Phase 3.
- Resolve inspection and commission calculations before financial implementation.
- Resolve booking timeout and appointment transitions before Phase 5.
- Resolve review, payment, and commission visibility before Phase 6.

**Final recommendation:** Proceed with Phase 0 after confirming the project structure and installed SDK. Continue resolving business decisions before the phases that depend on them.

No pending business rule should be silently implemented as if it were confirmed.