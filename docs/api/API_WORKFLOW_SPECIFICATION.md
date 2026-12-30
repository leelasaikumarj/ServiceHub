# ServiceHub – API Workflow Specification

**Document Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Project:** ServiceHub  
**Backend:** ASP.NET Core Web API  
**Frontend:** React + TypeScript  
**Database:** SQL Server  
**Real-Time Communication:** SignalR  

---

## Phase 3 implemented customer request flow

The customer selects an active category/service, supplies the request type, description,
inspection indication, address and coordinates, then submits
`POST /api/v1/customer/service-requests`. The API resolves the caller's CustomerProfile from
the signed `oid` claim, validates that the service and category are active, stores the selected
location snapshot, and creates an Open request with `ExpiresAt = CreatedAt + 7 days`.
The owner can page/filter requests, view details, and cancel an Open, unexpired request.
A database-polling worker atomically closes due Open requests and records `ClosedAt`.
Saved locations, map/geocoder integration, file uploads, quotations and bookings are outside
this phase; expiry eligibility must be extended when quote/booking tables are introduced.

# 1. Introduction

## 1.1 Purpose

This document describes how the ServiceHub backend APIs work together to execute the application's business workflows.

The API Specification defines individual endpoints.

This document defines:

- The sequence in which APIs are called.
- Which user performs each operation.
- What happens after each operation.
- How entity statuses change.
- What validations are required.
- What happens when an operation fails.
- How different modules interact.
- How the system maintains data consistency.

## 1.2 Main Application Roles

| Role | Responsibilities |
|---|---|
| Customer | Creates service requests, receives quotations, negotiates and books services |
| Professional | Discovers service requests, submits quotations, performs inspections and provides services |
| Admin | Manages users, monitors operations and manages financial settlements |

One user account may have both Customer and Professional profiles.

## 1.3 Core ServiceHub Workflow

The main workflow is:

```mermaid
flowchart TD
    A[Customer Registration] --> B[Create Service Request]
    B --> C[Professionals Discover Request]
    C --> D[Multiple Professionals Submit Quotations]
    D --> E[Customer Reviews Quotations]
    E --> F{Customer Decision}
    F -->|Reject| G[Quotation Rejected]
    F -->|Negotiate| H[Negotiation]
    H --> E
    F -->|Select| I[Booking Connection]
    I --> J[Appointment Scheduling]
    J --> K[Appointment Confirmation]
    K --> L[Service Execution]
    L --> M[Service Completion]
    M --> N[Customer Payment]
    N --> O[Commission Generation]
    O --> P[Professional Commission Settlement]
    P --> Q[Customer Review]
```

A ServiceRequest can receive multiple quotations. The customer considers them individually and can proceed with only one active BookingConnection at a time.

---

# 2. Workflow 1 – User Registration and Authentication

## 2.1 Objective

Allow users to create accounts and access the application.

## 2.2 Workflow

```mermaid
flowchart TD
    A[Open Registration] --> B[Enter User Details]
    B --> C[Select Initial Profile Type]
    C --> D[Submit Registration]
    D --> E{Validation}
    E -->|Invalid| F[Return Validation Errors]
    E -->|Valid| G[Create Identity Account]
    G --> H[Create Selected Profile]
    H --> I[Registration Successful]
    I --> J[Login]
    J --> K[Generate JWT]
    K --> L[Access Authorized Dashboard]
```

## 2.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | POST `/auth/register` | Register user |
| 2 | POST `/auth/login` | Authenticate user |
| 3 | GET `/auth/me` | Retrieve authenticated user |
| 4 | GET `/profiles/me` | Retrieve available profiles |

## 2.4 Business Rules

- Email must be unique.
- Password must satisfy configured security requirements.
- User identity is managed through ASP.NET Core Identity.
- A user may create both Customer and Professional profiles.
- Each user can have at most one profile of each type.
- A user can access only authorized operations.

## 2.5 Expected Result

The user is authenticated and can access the appropriate application functionality.

---

# 3. Workflow 2 – Professional Profile Setup

## 3.1 Objective

Allow professionals to establish their service profiles.

## 3.2 Workflow

1. Professional logs in.
2. Professional creates or updates their profile.
3. Professional enters experience and description.
4. Professional selects service categories.
5. Professional adds service-specific details.
6. Professional saves service locations or relevant operating locations.
7. Professional submits verification information if required.
8. Professional becomes discoverable according to the approved verification and activation rules.

## 3.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | POST `/profiles/professional` | Create professional profile |
| 2 | PUT `/profiles/professional` | Update profile |
| 3 | POST `/professional-services` | Add offered service |
| 4 | GET `/service-categories` | Retrieve categories |
| 5 | PATCH `/professional/availability` | Update availability |
| 6 | GET `/professionals/{id}` | Retrieve professional profile |

## 3.4 Business Rules

- One user can offer multiple service categories.
- Duplicate professional-service associations are not permitted.
- Professionals can update only their own profiles.
- Administrative verification is separate from profile creation.

---

# 4. Workflow 3 – Customer Creates a Service Request

## 4.1 Objective

Allow customers to describe their service requirements.

There are two main customer scenarios:

**Scenario A:** Customer knows the problem.

**Scenario B:** Customer does not know the exact problem and requires professional inspection.

Both scenarios begin with a ServiceRequest.

## 4.2 Workflow

```mermaid
flowchart TD
    A[Customer Dashboard] --> B[Select Service Category]
    B --> C[Describe Problem]
    C --> D[Select Service Location]
    D --> E[Submit Request]
    E --> F[Backend Validation]
    F --> G{Valid?}
    G -->|No| H[Return Errors]
    G -->|Yes| I[Create ServiceRequest]
    I --> J[Set Request Expiry]
    J --> K[Request Available to Professionals]
```

## 4.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | GET `/service-categories` | Retrieve categories |
| 2 | POST `/locations` | Save or select location |
| 3 | POST `/service-requests` | Create request |
| 4 | GET `/service-requests/my-requests` | Retrieve customer requests |
| 5 | GET `/service-requests/{id}` | Retrieve request details |

## 4.4 Request Information

A ServiceRequest contains:

- Customer.
- Service category.
- Problem title.
- Problem description.
- Service location.
- Latitude and longitude through the associated location.
- Request status.
- Creation timestamp.
- Expiry timestamp.

## 4.5 Business Rules

- A customer can create multiple requests.
- Each request has an independent ID and lifecycle.
- Duplicate or similar requests are not detected automatically in the MVP.
- A request without quotations remains active for seven days.
- If no quotation is received within seven days, the request automatically closes and the customer is notified.
- Request expiry must not incorrectly terminate an existing active booking connection.

---

# 5. Workflow 4 – Professional Discovers Service Requests

## 5.1 Objective

Allow professionals to discover relevant customer requests.

## 5.2 Workflow

1. Professional logs in.
2. Professional opens available service requests.
3. Backend retrieves requests matching the professional's offered service categories.
4. Backend returns relevant request details.
5. Professional reviews the request.
6. Professional decides whether to submit a quotation.

## 5.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | GET `/service-requests/available` | Retrieve available requests |
| 2 | GET `/service-requests/{id}` | Retrieve request details |
| 3 | GET `/locations/{id}` | Retrieve service location where authorized |

## 5.4 Business Rules

- Professionals can access only eligible requests.
- Professionals must not access private customer information unnecessarily.
- Professionals can respond only to relevant service categories.
- Request visibility and eligibility must be validated by the backend.

Location-based request distribution and radius broadcasting are future scope unless separately approved.

---

# 6. Workflow 5 – Multiple Professionals Submit Quotations

## 6.1 Objective

Allow multiple professionals to submit quotations for the same ServiceRequest.

This is a central ServiceHub workflow.

A single request may receive quotations from several professionals.

## 6.2 Workflow

```mermaid
flowchart TD
    A[Active ServiceRequest] --> B[Professional A Views Request]
    A --> C[Professional B Views Request]
    A --> D[Professional C Views Request]
    B --> E[Professional A Submits Quotation]
    C --> F[Professional B Submits Quotation]
    D --> G[Professional C Submits Quotation]
    E --> H[Quotation A Stored]
    F --> I[Quotation B Stored]
    G --> J[Quotation C Stored]
    H --> K[Customer Notified]
    I --> K
    J --> K
    K --> L[Customer Views All Valid Quotations]
```

## 6.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | GET `/service-requests/available` | Professional views requests |
| 2 | GET `/service-requests/{id}` | Professional views details |
| 3 | POST `/quotations` | Submit quotation |
| 4 | GET `/quotations/my-quotations` | Retrieve professional quotations |
| 5 | GET `/quotations/request/{requestId}` | Customer retrieves received quotations |

## 6.4 Business Rules

- Multiple professionals can submit quotations for one request.
- One professional can submit only one original quotation for the same request.
- Original quotation amounts are immutable.
- Each quotation has its own expiry timestamp.
- Quotation validity ends at the earlier of seven-day expiry or completion.
- Customers must be notified when new quotations arrive.
- A quotation cannot be submitted for an expired or closed request.

## 6.5 Expected Result

The customer receives multiple independent quotations for comparison.

## 6.6 Phase 4 Implementation

1. The professional discovery query resolves the authenticated professional profile.
2. It includes only Open, unexpired requests whose service and category are active and whose
   service is associated with an active ProfessionalServices record.
3. It excludes requests owned by the same Identity user that has a CustomerProfile.
4. Each eligible professional may submit one original quotation for a request.
5. SQL Server enforces `ServiceRequestId + ProfessionalProfileId` uniqueness.
6. Quotation validity expires at the earlier of submission plus seven days and the request expiry
   timestamp. Service-completion expiry remains deferred until the service-completion workflow is
   implemented.
7. The one-minute quotation expiry processor changes due Submitted quotations to Expired.
8. A request remains Open when an active Submitted quotation exists. When its active quotations
   expire or are cancelled/rejected, normal request expiry processing may close it if due.
9. Customer acceptance, booking, negotiation and professional revisions are deferred.

---

# 7. Workflow 6 – Customer Reviews and Rejects Quotations

## 7.1 Objective

Allow customers to evaluate received quotations independently.

## 7.2 Workflow

1. Customer opens a service request.
2. Customer views all valid quotations.
3. Customer compares professionals.
4. Customer opens a quotation.
5. Customer either rejects it, negotiates or proceeds with it.

## 7.3 Rejecting a Quotation

API:

`POST /quotations/{id}/reject`

Workflow:

1. Validate that the customer owns the request.
2. Validate that the quotation belongs to the request.
3. Validate that the quotation is eligible for rejection.
4. Update the quotation status to Rejected.
5. Record the action.
6. Notify the professional.
7. Keep other valid quotations available.

## 7.4 Important Business Rules

- Rejecting one quotation does not reject the other quotations.
- The customer can continue evaluating remaining valid quotations.
- Rejected quotations must remain in historical records.
- Rejection must not automatically close the ServiceRequest.

---

# 8. Workflow 7 – Inspection-Based Service Request

## 8.1 Objective

Support customers who cannot identify the exact problem or repair cost.

The professional inspects the issue and provides a quotation.

## 8.2 Workflow

```mermaid
flowchart TD
    A[Professional Inspects Issue] --> B[Record Inspection Findings]
    B --> C[Provide Quotation]
    C --> D[Customer Reviews Quotation]
    D --> E{Customer Decision}
    E -->|Accept Immediately| F[Pay Quotation Amount]
    E -->|Decide Later| G[Pay Inspection Fee]
    E -->|Reject| H[Pay Inspection Fee]
    G --> I[Professional Leaves]
    I --> J{Accept Within 7 Days?}
    J -->|Yes| K[Apply 50% Inspection Fee Credit]
    J -->|No| L[Inspection Decision Window Expires]
    K --> M[Proceed With Booking]
    H --> N[Inspection Process Ends]
```

## 8.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | POST `/inspections` | Record inspection |
| 2 | GET `/inspections/{id}` | Retrieve inspection details |
| 3 | POST `/inspections/{id}/decision` | Submit customer decision |
| 4 | POST `/payments` | Record applicable payment |
| 5 | POST `/quotations/{id}/accept` | Proceed after acceptance |

## 8.4 Scenario A – Immediate Acceptance

1. Professional inspects the issue.
2. Professional records findings.
3. Professional provides quotation.
4. Customer accepts immediately.
5. Customer pays the quotation amount.
6. No separate inspection fee is collected.
7. Booking workflow proceeds.

## 8.5 Scenario B – Decide Later

1. Professional inspects the issue.
2. Professional provides quotation.
3. Customer selects Decide Later.
4. Customer pays the inspection fee.
5. Professional leaves.
6. Customer has seven days to decide.
7. If accepted within seven days, 50% of the inspection fee already paid is credited against the quotation amount.
8. Booking workflow proceeds.

Calculation:

`Amount Payable = Quotation Amount - (Inspection Fee × 50%)`

## 8.6 Scenario C – Rejection

1. Professional inspects the issue.
2. Professional provides quotation.
3. Customer rejects the quotation.
4. Customer pays the inspection fee.
5. Inspection process ends.

## 8.7 Business Rules

- Inspection fee is collected only when the customer chooses Decide Later or rejects after inspection.
- Immediate acceptance does not require a separate inspection fee.
- Only one inspection record is permitted per quotation under the proposed database design.
- Inspection credit must be calculated by the backend.
- The seven-day decision period must be enforced by the backend.
- The inspection fee and credit must be traceable in financial records.

---

# 9. Workflow 8 – Quotation Negotiation

## 9.1 Objective

Allow customers and professionals to negotiate service prices before mutual agreement.

## 9.2 Workflow

```mermaid
sequenceDiagram
    participant C as Customer
    participant API as ServiceHub API
    participant P as Professional

    C->>API: Submit negotiation offer
    API->>API: Validate quotation and participants
    API->>P: Notify new offer

    P->>API: Accept, reject or submit counteroffer
    API->>API: Record response

    alt Offer Accepted
        API->>C: Notify mutual agreement
        API->>P: Notify mutual agreement
        API->>API: Store final agreed amount
    else Offer Rejected
        API->>C: Notify rejection
    else Counteroffer Submitted
        API->>C: Notify counteroffer
    end
```

## 9.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | POST `/negotiations/offers` | Submit offer |
| 2 | GET `/negotiations/quotations/{id}/offers` | Retrieve offer history |
| 3 | POST `/negotiations/offers/{id}/accept` | Accept offer |
| 4 | POST `/negotiations/offers/{id}/reject` | Reject offer |

## 9.4 Business Rules

- Negotiation is allowed until mutual agreement.
- Both parties can participate.
- All offers must be preserved.
- Original quotation must not be modified.
- Final agreed amount must be stored separately.
- Negotiation ends after mutual agreement.
- Expired or cancelled quotations cannot continue negotiation.

---

# 10. Workflow 9 – Customer Selects a Professional

## 10.1 Objective

Allow customers to proceed with one professional while preserving other valid quotations.

## 10.2 Workflow

```mermaid
flowchart TD
    A[Customer Views Valid Quotations] --> B[Selects One Quotation]
    B --> C[Backend Validates Request and Quotation]
    C --> D{Existing Active Booking?}
    D -->|Yes| E[Reject New Acceptance]
    D -->|No| F[Create BookingConnection]
    F --> G[Associate Selected Quotation]
    G --> H[Update Selected Quotation Workflow]
    H --> I[Preserve Other Valid Quotations]
    I --> J[Continue Booking Workflow]
```

## 10.3 API

`POST /quotations/{id}/accept`

## 10.4 Business Rules

- Customer can proceed with only one active professional-booking connection at a time for a request.
- Other valid quotations must remain available.
- A selected quotation must be valid.
- The backend must prevent simultaneous acceptances.
- The booking connection and quotation must be updated transactionally.

## 10.5 Sequential Selection

Customers may consider different professionals sequentially.

For example:

1. Customer selects Professional A.
2. Booking connection with A is cancelled before appointment confirmation.
3. A's quotation becomes Cancelled, not Rejected.
4. Other valid quotations remain available.
5. Customer may proceed with Professional B.

The customer must not have multiple active booking connections for the same request.

---

# 11. Workflow 10 – Booking Connection and Appointment Scheduling

## 11.1 Objective

Convert the selected quotation into a scheduled appointment.

## 11.2 Workflow

```mermaid
sequenceDiagram
    participant C as Customer
    participant API as ServiceHub API
    participant P as Professional

    C->>API: Accept quotation
    API->>API: Create BookingConnection
    API->>P: Notify booking request

    P->>API: Propose appointment slots
    API->>C: Notify available slots

    C->>API: Select appointment slot
    API->>API: Create/update Appointment

    API->>P: Notify selected slot
    API->>C: Notify appointment details
```

## 11.3 API Sequence

| Step | API | Action |
|---|---|---|
| 1 | POST `/quotations/{id}/accept` | Accept quotation |
| 2 | GET `/bookings/{id}` | Retrieve booking details |
| 3 | POST `/appointments/booking/{bookingId}/proposals` | Professional proposes slots |
| 4 | GET `/appointments/booking/{bookingId}/proposals` | Customer retrieves slots |
| 5 | POST `/appointments/proposals/{id}/select` | Customer selects slot |
| 6 | GET `/appointments/{id}` | Retrieve appointment |

## 11.4 Business Rules

- One BookingConnection has one Appointment.
- Professionals propose available appointment slots.
- Customers select an available slot.
- Appointment status and BookingConnection status are independent.
- Appointment confirmation must be recorded.
- Rescheduling is not supported in the MVP.
- Customer cannot cancel after appointment confirmation.

## 11.5 Pending Timing Rules

Previously discussed booking timing included:

- A reminder after one hour.
- A timeout after three hours.

The exact starting event, responsible actor and timeout consequence must be confirmed before implementation.

These timings must not be silently applied to every booking action.

---

# 12. Workflow 11 – Booking Cancellation

## 12.1 Objective

Handle cancellation of a booking connection before appointment confirmation.

## 12.2 Workflow

```mermaid
flowchart TD
    A[BookingConnection Active] --> B[Cancellation Requested]
    B --> C[Backend Validates Actor and Status]
    C --> D{Appointment Confirmed?}
    D -->|Yes| E[Reject Customer Cancellation]
    D -->|No| F[Process Permitted Cancellation]
    F --> G[Mark BookingConnection Cancelled]
    G --> H[Mark Associated Quotation Cancelled]
    H --> I[Preserve Other Valid Quotations]
    I --> J[Notify Participants]
```

## 12.3 API

`POST /bookings/{id}/cancel`

## 12.4 Business Rules

- Customer cancellation after appointment confirmation is not supported.
- If a booking connection is cancelled, its quotation becomes Cancelled, not Rejected.
- Other valid quotations remain available.
- The ServiceRequest must not automatically become Cancelled merely because one booking connection is cancelled.
- Cancellation must be recorded in the audit history where applicable.

---

# 13. Workflow 12 – Real-Time Chat

## 13.1 Objective

Allow customers and professionals to communicate about an active booking connection.

## 13.2 Workflow

```mermaid
sequenceDiagram
    participant C as Customer
    participant H as SignalR Hub
    participant API as Backend
    participant P as Professional
    participant DB as SQL Server

    C->>H: Connect
    P->>H: Connect

    C->>H: Join booking chat
    H->>API: Validate booking participant
    API->>DB: Verify booking access
    DB-->>API: Authorization result

    C->>H: Send message
    H->>API: Validate booking status
    API->>DB: Save message
    DB-->>API: Message saved
    API->>H: Broadcast message
    H->>P: Receive message
```

## 13.3 API and SignalR Operations

| Operation | Action |
|---|---|
| GET `/chat/booking/{id}/messages` | Retrieve chat history |
| POST `/chat/booking/{id}/messages` | Send a message |
| JoinBookingChat | Join chat |
| SendMessage | Send real-time message |
| ReceiveMessage | Receive message |
| LeaveBookingChat | Leave chat |

## 13.4 Business Rules

- Chat belongs to a BookingConnection.
- Only the customer and professional associated with that booking can access it.
- Messages must be persisted.
- SignalR group membership must be authorized.
- Chat becomes read-only after booking completion or cancellation.
- The backend must reject new messages after the chat becomes read-only.

---

# 14. Workflow 13 – Service Completion

## 14.1 Objective

Record the completion of the professional's service.

## 14.2 Workflow

1. Professional performs the service.
2. Appointment progresses according to the approved lifecycle.
3. Service completion is recorded.
4. Appointment status becomes Completed.
5. Related booking workflow is updated according to the approved transition rules.
6. Chat becomes read-only.
7. Payment and commission processing can proceed.
8. Customer becomes eligible to submit a review.

## 14.3 API

`PATCH /appointments/{id}/status`

Example request:

```json
{
  "status": "Completed"
}
```

## 14.4 Business Rules

- Only authorized participants or administrators can perform permitted status changes.
- Status transitions must be validated by the backend.
- Completion must not be recorded twice.
- Completion should trigger the appropriate notifications.
- No revisit or service-guarantee workflow is included in the MVP.

---

# 15. Workflow 14 – Customer Payment

## 15.1 Objective

Record payments made by customers.

## 15.2 Workflow

```mermaid
flowchart TD
    A[Payment Obligation Created] --> B[Customer Pays in Cash]
    B --> C[Authorized User Records Payment]
    C --> D[Backend Validates Amount and Obligation]
    D --> E{Valid?}
    E -->|No| F[Return Error]
    E -->|Yes| G[Create Payment Record]
    G --> H[Create Payment Allocation]
    H --> I[Update Payment Status]
    I --> J[Maintain Financial History]
```

## 15.3 API

`POST /payments`

Example request:

```json
{
  "bookingConnectionId": 901,
  "amount": 2500.00,
  "paymentMethod": "Cash"
}
```

The exact payment allocation payload must follow the approved database model.

## 15.4 Business Rules

- Cash payments are supported.
- Payment records must be preserved.
- Payment amounts must be validated against the applicable obligation.
- Payment allocations must be traceable.
- Inspection fee payments must be supported independently of repair payments.
- Payment corrections must not overwrite original records.

---

# 16. Workflow 15 – Refunds and Reversals

## 16.1 Objective

Allow administrators to record full payment refunds or reversals.

## 16.2 Workflow

1. Administrator opens the payment.
2. Administrator reviews payment details.
3. Administrator initiates an adjustment.
4. Administrator provides a reason.
5. Backend validates the adjustment.
6. A separate PaymentAdjustment record is created.
7. Original payment remains unchanged.
8. Audit log records the action.

## 16.3 API

`POST /payments/{id}/adjustments`

Example:

```json
{
  "adjustmentType": "Refund",
  "reason": "Payment correction"
}
```

## 16.4 Business Rules

- Only full refunds and reversals are supported in the MVP.
- Partial refunds are not supported.
- Adjustments require administrative authorization.
- Original payment records remain preserved.
- Every adjustment must be auditable.

---

# 17. Workflow 16 – Commission Generation

## 17.1 Objective

Calculate ServiceHub's commission from completed services.

## 17.2 Workflow

```mermaid
flowchart TD
    A[Service Completed] --> B[Retrieve Final Agreed Amount]
    B --> C[Calculate 10 Percent Commission]
    C --> D[Exclude Inspection Fee]
    D --> E[Create CommissionRecord]
    E --> F[Mark Commission Outstanding]
    F --> G[Display in Admin Dashboard]
```

## 17.3 Calculation

`Commission Amount = Final Agreed Service Amount × 10%`

Example:

Final agreed service amount = ₹2,500

Commission rate = 10%

Commission:

`2500 × 0.10 = ₹250`

Inspection fees are excluded.

## 17.4 Business Rules

- Commission is generated using the final agreed service amount.
- Inspection fees are excluded.
- Commission information is visible only to administrators.
- Commission must not be automatically deducted from customer payments.
- Professional settles the commission with ServiceHub in cash.

---

# 18. Workflow 17 – Commission Settlement

## 18.1 Objective

Allow professionals to settle outstanding commission obligations with ServiceHub.

## 18.2 Workflow

```mermaid
flowchart TD
    A[Professional Pays Commission in Cash] --> B[Admin Opens Settlement Screen]
    B --> C[Select Professional]
    C --> D[Select Outstanding Obligations]
    D --> E[Enter Received Amount]
    E --> F[Backend Validates Full Obligations]
    F --> G{Valid?}
    G -->|No| H[Reject Settlement]
    G -->|Yes| I[Create CommissionSettlement]
    I --> J[Create SettlementAllocations]
    J --> K[Mark Obligations Settled]
    K --> L[Audit Settlement]
```

## 18.3 API

`POST /commissions/admin/settlements`

## 18.4 Example

A professional has:

| Commission Record | Amount |
|---|---:|
| Commission A | ₹250 |
| Commission B | ₹400 |
| Total | ₹650 |

The professional pays ₹650 in cash.

One CommissionSettlement is created for ₹650.

Two SettlementAllocations are created:

- ₹250 allocated to Commission A.
- ₹400 allocated to Commission B.

## 18.5 Business Rules

- Partial commission settlements are not supported.
- A settlement can cover multiple commission obligations.
- Each obligation must be settled in full.
- Allocations must match the amount received.
- The settlement must belong to the relevant professional.
- Settlements must be auditable.

---

# 19. Workflow 18 – Reviews and Ratings

## 19.1 Objective

Allow customers to review professionals after completed services.

## 19.2 Workflow

1. Service is completed.
2. Customer becomes eligible to review.
3. Customer opens the review page.
4. Customer submits rating and comment.
5. Backend validates eligibility.
6. Review is saved.
7. Professional rating is updated or recalculated.

## 19.3 API

`POST /reviews`

Example:

```json
{
  "bookingConnectionId": 901,
  "rating": 5,
  "comment": "The professional completed the work successfully."
}
```

## 19.4 Business Rules

- Only eligible customers can submit reviews.
- One review is allowed per applicable booking.
- Reviews are immutable.
- Customers cannot modify submitted reviews.
- Review eligibility must be checked on the backend.

---

# 20. Workflow 19 – Notifications

## 20.1 Objective

Keep users informed about important activities.

## 20.2 Notification Events

| Event | Recipient |
|---|---|
| New quotation received | Customer |
| Quotation accepted | Professional |
| Quotation rejected | Professional |
| Negotiation offer received | Other negotiation participant |
| Booking connection created | Professional and Customer |
| Appointment slot proposed | Customer |
| Appointment selected | Professional |
| Appointment confirmed | Both participants |
| New chat message | Other participant |
| Request expired | Customer |
| Quotation expired | Relevant participants |
| Booking reminder | Relevant participant |
| Booking timeout | Relevant participants |
| Service completed | Customer and Professional |
| Commission recorded | Admin |
| Commission settled | Admin |

## 20.3 Notification Processing

Notifications can be delivered through:

- In-app notifications.
- Email notifications.
- Real-time notifications using SignalR where appropriate.

Notification creation must be coordinated with the underlying business operation.

---

# 21. Workflow 20 – Background Processing

## 21.1 Objective

Handle time-dependent operations automatically.

## 21.2 Technology

ASP.NET Core BackgroundService using database-backed polling.

Hangfire is not required for the MVP.

## 21.3 Background Operations

| Operation | Trigger |
|---|---|
| Request Expiry | ServiceRequest reaches expiry timestamp without quotations |
| Quotation Expiry | Quotation reaches expiry timestamp |
| Booking Reminder | Configured reminder deadline is reached |
| Booking Timeout | Configured timeout deadline is reached |
| Notification Generation | Scheduled notification becomes due |

## 21.4 Processing Requirements

- Store timestamps in UTC.
- Persist processing state.
- Prevent duplicate execution.
- Support recovery after application restart.
- Log failures.
- Use transactions for related updates.
- Ensure operations are idempotent.

## 21.5 Request Expiry

If a ServiceRequest receives no quotations within seven days:

1. Background service identifies the expired request.
2. Backend validates that no quotation has been received.
3. Request is closed.
4. Customer is notified.

## 21.6 Quotation Expiry

If a quotation reaches its expiry timestamp:

1. Background service identifies the quotation.
2. Backend validates that it is still eligible for expiry.
3. Quotation status changes to Expired.
4. Relevant participants are notified.

A quotation associated with a completed or cancelled workflow must not be incorrectly processed as an active quotation.

---

# 22. Workflow 21 – Administrative Operations

## 22.1 Objective

Provide administrators with the ability to manage and monitor ServiceHub.

## 22.2 Main Operations

- View users.
- Manage professional verification.
- Manage service categories.
- Monitor service requests.
- Monitor quotations.
- Monitor booking connections.
- Monitor appointments.
- View payment records.
- Manage refunds and reversals.
- View commission obligations.
- Record commission settlements.
- Review audit logs.

## 22.3 Security

All administrative APIs must require Admin authorization.

Financial and administrative operations must be recorded in AuditLogs.

---

# 23. Entity Lifecycle Separation

A major implementation requirement is that related entities must not be treated as a single lifecycle.

| Entity | Responsibility |
|---|---|
| ServiceRequest | Tracks customer's service requirement |
| Quotation | Tracks professional's original quotation |
| NegotiationOffer | Tracks individual negotiation proposals |
| InspectionRecord | Tracks inspection information |
| BookingConnection | Tracks customer's selected professional connection |
| Appointment | Tracks scheduled service appointment |
| Payment | Tracks customer payment |
| CommissionRecord | Tracks ServiceHub commission obligation |
| CommissionSettlement | Tracks professional's cash settlement |
| Review | Tracks customer feedback |

Changing one entity's status must not automatically change unrelated entities unless the approved business workflow explicitly requires it.

---

# 24. Important Workflow Failure Scenarios

The backend must handle the following scenarios.

| Scenario | Expected Behaviour |
|---|---|
| Customer submits invalid request | Return validation errors |
| Professional submits duplicate quotation | Reject duplicate submission |
| Professional quotes on expired request | Reject submission |
| Customer rejects one quotation | Preserve other valid quotations |
| Customer accepts expired quotation | Reject acceptance |
| Customer accepts another quotation while active booking exists | Reject acceptance |
| Two quotations accepted simultaneously | Allow at most one active booking connection |
| Booking connection cancelled before confirmation | Mark connection and associated quotation Cancelled |
| Customer attempts cancellation after appointment confirmation | Reject operation |
| Inspection fee credit requested after seven days | Reject or handle according to approved expiry policy |
| Duplicate inspection record submitted | Reject duplicate |
| Duplicate appointment created | Reject duplicate |
| Unauthorized user accesses chat | Return Forbidden |
| Message sent after chat becomes read-only | Reject message |
| Duplicate payment adjustment | Reject duplicate adjustment |
| Partial commission settlement attempted | Reject settlement |
| Commission obligation already settled | Reject duplicate allocation |
| Background service restarts | Recover pending operations |
| Background job executes twice | Prevent duplicate business effects |

---

# 25. Transaction and Concurrency Requirements

Certain workflows involve multiple database updates and must be handled transactionally.

## 25.1 Quotation Acceptance

The following must be coordinated:

1. Validate quotation.
2. Validate request.
3. Check active booking connection.
4. Create BookingConnection.
5. Update selected quotation workflow status.
6. Preserve other valid quotations.
7. Commit transaction.

Use database constraints and appropriate concurrency handling to prevent multiple active booking connections.

**Current implementation boundary:** the implemented customer acceptance operation records the
accepted quotation, agreed original amount, decision timestamp and eligible inspection credit. It
does not create a BookingConnection; booking creation remains a later workflow. SQL Server locking
and a filtered unique index ensure at most one accepted quotation per request. Inspection fees are
paid directly to the professional: customer acknowledgement records `AwaitingConfirmation`, and
only the quotation-owning professional can confirm receipt as `Paid`. A confirmed fee receives a
50% credit only when acceptance occurs within seven days of confirmation and before quotation
expiry. The application does not collect or transfer this payment.

## 25.2 Commission Settlement

The following must be coordinated:

1. Validate professional.
2. Validate commission obligations.
3. Validate full settlement amounts.
4. Create CommissionSettlement.
5. Create SettlementAllocations.
6. Update CommissionRecords.
7. Commit transaction.

## 25.3 Payment Adjustment

The following must be coordinated:

1. Validate original payment.
2. Validate adjustment type and amount.
3. Check for duplicate adjustment.
4. Create PaymentAdjustment.
5. Record audit information.
6. Commit transaction.

## 25.4 Chat Message

The following must be coordinated:

1. Authenticate sender.
2. Validate booking participation.
3. Validate chat access.
4. Validate booking status.
5. Persist message.
6. Broadcast message.

A message must not be broadcast as successfully sent before it is persisted.

---

# 26. Workflow Testing Matrix

| Test ID | Scenario | Expected Result |
|---|---|---|
| WF-001 | Customer creates request | Request created |
| WF-002 | Multiple professionals submit quotations | All valid quotations stored |
| WF-003 | Same professional submits duplicate quotation | Rejected |
| WF-004 | Customer rejects one quotation | Other quotations remain active |
| WF-005 | Customer negotiates quotation | Offers preserved |
| WF-006 | Customer accepts negotiated offer | Final amount stored |
| WF-007 | Customer accepts one quotation | One active BookingConnection |
| WF-008 | Customer attempts second active booking | Rejected |
| WF-009 | Booking cancelled before confirmation | Associated quotation Cancelled |
| WF-010 | Customer selects Decide Later | Inspection fee collected |
| WF-011 | Customer accepts within seven days | 50% inspection credit applied |
| WF-012 | Customer rejects after inspection | Inspection fee collected |
| WF-013 | Customer accepts immediately | No separate inspection fee |
| WF-014 | Appointment confirmed | Appointment updated |
| WF-015 | Customer cancels after confirmation | Rejected |
| WF-016 | Unauthorized user accesses chat | Forbidden |
| WF-017 | Chat after completion | Read-only |
| WF-018 | Service completed | Completion recorded |
| WF-019 | Commission generated | 10% calculated correctly |
| WF-020 | One settlement covers multiple obligations | All allocated correctly |
| WF-021 | Partial commission settlement | Rejected |
| WF-022 | Full refund recorded | Original payment preserved |
| WF-023 | Duplicate review | Rejected |
| WF-024 | Request expires without quotations | Automatically closed |
| WF-025 | Background service restarts | Pending operations recovered |

---

# 27. Open Workflow Decisions

The following details must be approved before implementation.

| ID | Question | Current Position |
|---|---|---|
| WF-01 | Exact BookingConnection status values | Pending |
| WF-02 | Exact Appointment status transitions | Proposed, pending approval |
| WF-03 | Who can cancel before appointment confirmation? | Requires confirmation |
| WF-04 | What event starts the one-hour reminder? | Requires confirmation |
| WF-05 | What event starts the three-hour timeout? | Requires confirmation |
| WF-06 | What happens when the three-hour timeout occurs? | Requires confirmation |
| WF-07 | Does the customer have a specific time window to accept an inspection quotation after Decide Later? | Seven days |
| WF-08 | What happens to remaining quotations after a completed booking? | Requires confirmation |
| WF-09 | Who records service completion? | Requires confirmation |
| WF-10 | When exactly is the customer payment recorded? | Requires confirmation |
| WF-11 | How are failed or reversed commission settlements handled? | Requires confirmation |
| WF-12 | Can an administrator correct an appointment status? | Requires confirmation |

These decisions must be resolved before the affected workflows are implemented.

---

# 28. Final Development Guideline

The implementation must follow this order:

1. Understand the business workflow.
2. Validate the relevant business decisions.
3. Identify affected entities.
4. Validate database relationships.
5. Define API request and response DTOs.
6. Implement application-layer business logic.
7. Implement database operations.
8. Expose API endpoints.
9. Integrate React frontend.
10. Test normal and exceptional workflows.
11. Update documentation.

The API must enforce the business rules even when requests originate outside the React frontend.

**The backend is the authoritative source for workflow state and business-rule validation.**

---

# 29. Next Documentation Step

After approval of this document:

1. Finalize pending workflow decisions.
2. Finalize the API endpoint list.
3. Define detailed request and response DTOs.
4. Prepare the API authorization matrix.
5. Prepare the database migration plan.
6. Prepare the module-wise implementation checklist.
7. Begin Phase 1 – Project Foundation.