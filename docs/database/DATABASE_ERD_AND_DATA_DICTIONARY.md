# ServiceHub – Database ER Diagram and Data Dictionary

## Phase 3 implemented request schema

`ServiceRequests` has GUID `Id`, required `CustomerProfileId` and `ServiceId`, `Description`
(3000), `RequestType` (`KnownProblem` or `NeedsInspection`), `RequiresInspection`, required
`AddressLine` (500), `Latitude`/`Longitude` (`decimal(9,6)` with range checks), `Status`
(`Open`, `Closed`, `Cancelled`), `CreatedAt`, `UpdatedAt`, required `ExpiresAt`, nullable
`ClosedAt`/`CancelledAt`, and SQL Server `RowVersion`. The customer and service foreign keys
restrict deletion. The selected location is copied into the request as an immutable snapshot;
there is no standalone location table in this phase. The migration is additive and does not
change existing records. No quotation or booking entities exist yet, so their future expiry
protection must be added to the expiry eligibility query when those modules are introduced.

## Phase 2 implemented catalogue

This implementation note supersedes the proposed Phase 2 catalogue schema below, not the
unresolved financial requirements. `ServiceCategories` has GUID Id, Name (100), Description
(500), ImageUrl (500), IsActive, DisplayOrder and audit timestamps. `Services` has those
fields with Description (1000), and a required CategoryId. `ProfessionalServices` has a GUID
Id, required ProfessionalProfileId and ServiceId, ExperienceYears (0–100), Description
(1000), IsActive and audit timestamps. Names are unique case-insensitively globally for
categories and within a category for services; a profile/service pair is unique. All three
catalogue relationships use restricted deletion. Migration `20261223055152_Phase2ServiceCatalogue`
adds these tables without replacing Identity or profile tables.

The sample catalogue seed adds missing `Services` rows to existing categories without changing
existing service descriptions, statuses or professional associations. Category image paths refer
to API static assets; the seed does not add schema objects or financial fields.

**Document:** Database ER Diagram and Data Dictionary  
**Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Database:** Microsoft SQL Server  
**ORM:** Entity Framework Core  
**Project:** ServiceHub

---

# 1. Purpose

This document defines the proposed database structure for ServiceHub.

It establishes:

- Database entities and their responsibilities.
- Primary and foreign keys.
- Relationships between entities.
- Column names and data types.
- Unique constraints.
- Indexes.
- Financial data storage.
- Entity lifecycle separation.
- Data integrity requirements.

The database must support the confirmed ServiceHub business decisions BD-01 through BD-15.

The database design must not combine unrelated business processes into a single table.

For example:

- A ServiceRequest is not a Quotation.
- A Quotation is not a BookingConnection.
- A BookingConnection is not an Appointment.
- A Payment is not a CommissionSettlement.

Each entity has its own lifecycle.

# 2. Technology and Database Conventions

| Item | Proposed Standard |
|---|---|
| Database | SQL Server |
| ORM | Entity Framework Core |
| Primary keys | BIGINT IDENTITY for business entities |
| Identity user ID | GUID |
| Foreign keys | Match referenced primary-key type |
| Financial amounts | DECIMAL(18,2) |
| Latitude/Longitude | DECIMAL(9,6) |
| Date/time | DATETIME2 |
| Date/time storage | UTC |
| Boolean values | BIT |
| Text | NVARCHAR |
| Concurrency | ROWVERSION where appropriate |
| Soft deletion | IsDeleted where business requirements justify it |

## 2.1 Naming Conventions

- Table names use PascalCase plural or consistent entity names.
- Column names use PascalCase.
- Primary keys use `Id`.
- Foreign keys use the referenced entity name followed by `Id`.
- Dates use descriptive suffixes such as `CreatedAtUtc`.
- Amounts use descriptive names such as `QuotedAmount`.
- Status values must be explicit and consistently named.

## 2.2 Financial Precision

All financial amounts must use:

`DECIMAL(18,2)`

Do not use FLOAT or REAL for financial calculations.

Store the original amount and any adjustments separately.

## 2.3 Audit Fields

Most transactional tables should include:

| Column | Type | Purpose |
|---|---|---|
| CreatedAtUtc | DATETIME2 | Record creation time |
| UpdatedAtUtc | DATETIME2 NULL | Last update time |
| CreatedByUserId | UNIQUEIDENTIFIER NULL | User who created the record |
| UpdatedByUserId | UNIQUEIDENTIFIER NULL | User who last updated it |
| RowVersion | ROWVERSION | Optimistic concurrency control |

Not every table requires every audit field. Financial and security-sensitive tables require particularly strong history preservation.

# 3. Database Module Overview

The database is divided into the following logical modules.

| Module | Main Tables |
|---|---|
| Identity and Profiles | AspNetUsers, AspNetRoles, CustomerProfiles, ProfessionalProfiles |
| Service Management | ServiceCategories, ProfessionalServices |
| Location Management | ServiceLocations |
| Service Requests | ServiceRequests |
| Quotations | Quotations |
| Inspection | InspectionRecords |
| Negotiation | NegotiationOffers |
| Booking | BookingConnections |
| Appointment | AppointmentSlotProposals, Appointments |
| Communication | ChatMessages |
| Notifications | Notifications |
| Financial Operations | Payments, PaymentAdjustments |
| Commission | CommissionRecords, CommissionSettlements, SettlementAllocations |
| Reviews | Reviews |
| Administration | AuditLogs |

# 4. Entity Relationship Diagram

The following diagram represents the proposed logical database relationships.

```mermaid
erDiagram

    AspNetUsers ||--o| CustomerProfiles : has
    AspNetUsers ||--o| ProfessionalProfiles : has

    ServiceCategories ||--o{ ProfessionalServices : contains
    ProfessionalProfiles ||--o{ ProfessionalServices : offers

    CustomerProfiles ||--o{ ServiceLocations : saves
    CustomerProfiles ||--o{ ServiceRequests : creates
    ServiceLocations ||--o{ ServiceRequests : selected_for

    ServiceCategories ||--o{ ServiceRequests : categorizes

    ServiceRequests ||--o{ Quotations : receives
    ProfessionalProfiles ||--o{ Quotations : submits

    Quotations ||--o| InspectionRecords : has
    Quotations ||--o{ NegotiationOffers : negotiates

    ServiceRequests ||--o{ BookingConnections : has
    Quotations ||--o{ BookingConnections : selected_for

    BookingConnections ||--o{ AppointmentSlotProposals : receives
    BookingConnections ||--o| Appointments : has

    BookingConnections ||--o{ ChatMessages : contains

    AspNetUsers ||--o{ Notifications : receives

    BookingConnections ||--o{ Payments : relates_to
    Payments ||--o{ PaymentAdjustments : adjusted_by

    BookingConnections ||--o| CommissionRecords : generates
    CommissionSettlements ||--o{ SettlementAllocations : contains
    CommissionRecords ||--o{ SettlementAllocations : allocated_to

    BookingConnections ||--o| Reviews : receives

    AspNetUsers ||--o{ AuditLogs : performs
```

This is a logical relationship diagram. The final physical ERD must also include every foreign key, lookup relationship, unique constraint and index.

# 5. Identity and Profile Tables

## 5.1 AspNetUsers

Use ASP.NET Core Identity for authentication and user management.

| Column | SQL Server Type | Constraints | Description |
|---|---|---|---|
| Id | UNIQUEIDENTIFIER | PK | User identifier |
| UserName | NVARCHAR(256) | Unique | Login username |
| NormalizedUserName | NVARCHAR(256) | Unique | Normalized username |
| Email | NVARCHAR(256) | Nullable | Email address |
| NormalizedEmail | NVARCHAR(256) | Nullable | Normalized email |
| EmailConfirmed | BIT | NOT NULL | Email verification |
| PasswordHash | NVARCHAR(MAX) | Nullable | Password hash |
| PhoneNumber | NVARCHAR(20) | Nullable | Phone number |
| PhoneNumberConfirmed | BIT | NOT NULL | Phone verification |
| TwoFactorEnabled | BIT | NOT NULL | Two-factor authentication |
| LockoutEnd | DATETIMEOFFSET | Nullable | Lockout expiration |
| AccessFailedCount | INT | NOT NULL | Failed login attempts |

Additional standard Identity columns must be retained as required by the installed Identity version.

Roles and user-role assignments should use the standard ASP.NET Core Identity tables.

## 5.2 CustomerProfiles

Stores customer-specific information.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Customer profile ID |
| UserId | UNIQUEIDENTIFIER | FK, UNIQUE | Associated user |
| FullName | NVARCHAR(150) | NOT NULL | Customer name |
| ProfileImageUrl | NVARCHAR(500) | NULL | Profile image |
| IsActive | BIT | NOT NULL | Profile status |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |
| UpdatedAtUtc | DATETIME2 | NULL | Last update |

Relationship:

One user can have zero or one CustomerProfile.

## 5.3 ProfessionalProfiles

Stores professional-specific information.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Professional profile ID |
| UserId | UNIQUEIDENTIFIER | FK, UNIQUE | Associated user |
| FullName | NVARCHAR(150) | NOT NULL | Professional name |
| BusinessName | NVARCHAR(200) | NULL | Business name |
| Description | NVARCHAR(2000) | NULL | Professional description |
| ExperienceYears | INT | NOT NULL | Experience |
| ProfileImageUrl | NVARCHAR(500) | NULL | Profile image |
| VerificationStatus | NVARCHAR(30) | NOT NULL | Verification state |
| IsActive | BIT | NOT NULL | Account availability |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |
| UpdatedAtUtc | DATETIME2 | NULL | Last update |

Proposed verification states:

- Pending
- Verified
- Rejected
- Suspended

The precise professional eligibility rules must be approved before implementation.

# 6. Service Management Tables

## 6.1 ServiceCategories

Defines service categories available on the platform.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Category ID |
| Name | NVARCHAR(100) | NOT NULL | Category name |
| Description | NVARCHAR(500) | NULL | Category description |
| IconUrl | NVARCHAR(500) | NULL | Category icon |
| IsActive | BIT | NOT NULL | Availability |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Examples:

- Plumbing
- Electrical
- Painting
- Makeup
- Catering
- Cleaning

Category management is an administrative operation.

## 6.2 ProfessionalServices

Connects professionals with the service categories they offer.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Service listing ID |
| ProfessionalProfileId | BIGINT | FK | Professional |
| ServiceCategoryId | BIGINT | FK | Category |
| Description | NVARCHAR(1000) | NULL | Service description |
| StartingPrice | DECIMAL(18,2) | NULL | Optional indicative price |
| IsActive | BIT | NOT NULL | Listing status |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Constraint:

A professional should not have duplicate active listings for the same category unless a separate business requirement permits multiple service packages.

Recommended unique index:

`ProfessionalProfileId + ServiceCategoryId`

# 7. Location Management

## 7.1 ServiceLocations

Stores saved customer or professional service locations.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Location ID |
| CustomerProfileId | BIGINT | FK, NULL | Customer owner |
| ProfessionalProfileId | BIGINT | FK, NULL | Professional owner |
| Label | NVARCHAR(100) | NULL | Home, Office, etc. |
| AddressLine | NVARCHAR(500) | NOT NULL | Address |
| Locality | NVARCHAR(150) | NULL | Locality |
| City | NVARCHAR(100) | NULL | City |
| State | NVARCHAR(100) | NULL | State |
| PostalCode | NVARCHAR(15) | NULL | Postal code |
| Latitude | DECIMAL(9,6) | NOT NULL | Latitude |
| Longitude | DECIMAL(9,6) | NOT NULL | Longitude |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Exactly one owner should be assigned:

- CustomerProfileId, or
- ProfessionalProfileId.

A database CHECK constraint should enforce this.

A ServiceRequest must reference the selected service location.

The selected location is not equivalent to continuous GPS tracking.

The MVP uses stored selected coordinates and straight-line distance calculations.

# 8. Service Request Table

## 8.1 ServiceRequests

Represents a customer's requirement.

This is one of the central tables in ServiceHub.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Request ID |
| CustomerProfileId | BIGINT | FK | Request owner |
| ServiceCategoryId | BIGINT | FK | Required service |
| ServiceLocationId | BIGINT | FK | Selected service location |
| Title | NVARCHAR(200) | NOT NULL | Request title |
| Description | NVARCHAR(3000) | NOT NULL | Issue description |
| RequiresInspection | BIT | NOT NULL | Inspection workflow required |
| Status | NVARCHAR(30) | NOT NULL | Request status |
| ExpiresAtUtc | DATETIME2 | NOT NULL | Request expiry |
| ClosedAtUtc | DATETIME2 | NULL | Closure timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |
| UpdatedAtUtc | DATETIME2 | NULL | Last update |

Proposed request statuses:

- Open
- InProgress
- Completed
- Closed
- Expired

These statuses require approval through the Entity Status and Transition Matrix.

Business rules:

1. A customer may create multiple independent requests.
2. Duplicate detection is not required in MVP (BD-15).
3. Requests without quotations remain active for seven days and then auto-close (BD-04).
4. Each request has independent quotations and booking connections.
5. Closing one request must not automatically close another.
6. A request must not be closed merely because one quotation is rejected.

# 9. Quotation Table

## 9.1 Quotations

Stores professional quotations submitted against service requests.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Quotation ID |
| ServiceRequestId | BIGINT | FK | Related request |
| ProfessionalProfileId | BIGINT | FK | Submitting professional |
| OriginalAmount | DECIMAL(18,2) | NOT NULL | Original submitted amount |
| Description | NVARCHAR(2000) | NULL | Quotation details |
| Status | NVARCHAR(30) | NOT NULL | Quotation status |
| SubmittedAtUtc | DATETIME2 | NOT NULL | Submission timestamp |
| ExpiresAtUtc | DATETIME2 | NOT NULL | Expiry timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed statuses:

- Submitted
- Negotiating
- Accepted
- Rejected
- Cancelled
- Expired

Rules:

1. The original quotation amount is immutable (BD-03).
2. One professional should submit at most one original quotation per request in MVP, unless that rule is explicitly changed.
3. A quotation expires at the earlier of seven-day expiry or completion (BD-06).
4. A cancelled booking connection results in the related quotation being Cancelled, not Rejected (BD-07).
5. Negotiation must not overwrite OriginalAmount.

Recommended unique index:

`ServiceRequestId + ProfessionalProfileId`

This enforces one original quotation per professional per request.

### Phase 4 implementation

The implemented SQL table is named `Quotations` and uses the EF Core migration
`20261229072824_Phase4ProfessionalQuotations`. It is linked to `ServiceRequests` and
`ProfessionalProfiles` with restricted deletion. The unique index is
`ProfessionalProfileId + ServiceRequestId`. Existing request and profile rows are unchanged.

# 10. Inspection Table

## 10.1 InspectionRecords

Stores the professional's inspection information.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Inspection ID |
| QuotationId | BIGINT | FK, UNIQUE | Related quotation |
| InspectionFee | DECIMAL(18,2) | NOT NULL | Inspection fee |
| Description | NVARCHAR(2000) | NULL | Inspection findings |
| QuotedRepairAmount | DECIMAL(18,2) | NOT NULL | Repair amount |
| DecisionStatus | NVARCHAR(30) | NOT NULL | Customer decision |
| InspectionFeePaid | BIT | NOT NULL | Fee collection status |
| DecisionDeadlineUtc | DATETIME2 | NOT NULL | Seven-day decision deadline |
| InspectedAtUtc | DATETIME2 | NOT NULL | Inspection timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed decision statuses:

- Pending
- AcceptedImmediately
- DecideLater
- AcceptedAfterDelay
- Rejected
- Expired

Important rules:

1. One quotation can have at most one InspectionRecord in MVP.
2. Inspection fee is collected only when the customer chooses Decide Later or rejects after inspection (BD-02).
3. Immediate acceptance requires payment of the quotation amount only.
4. If accepted within seven days after paying the inspection fee, the customer receives a credit equal to 50% of the inspection fee (BD-01).
5. If rejected, the inspection fee remains payable and the process ends.
6. Inspection decisions must be validated against timestamps.

The exact payment timing and the representation of unpaid inspection fees must be finalized in the financial workflow.

# 11. Negotiation Table

## 11.1 NegotiationOffers

Stores each negotiation offer independently.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Negotiation offer ID |
| QuotationId | BIGINT | FK | Related quotation |
| OfferedByUserId | UNIQUEIDENTIFIER | FK | User submitting offer |
| OfferedAmount | DECIMAL(18,2) | NOT NULL | Proposed amount |
| Message | NVARCHAR(1000) | NULL | Negotiation message |
| Status | NVARCHAR(30) | NOT NULL | Offer status |
| CreatedAtUtc | DATETIME2 | NOT NULL | Offer timestamp |
| RespondedAtUtc | DATETIME2 | NULL | Response timestamp |

Proposed statuses:

- Pending
- Accepted
- Rejected
- Withdrawn
- Superseded

Rules:

- Original quotation remains unchanged.
- Every negotiation offer is retained.
- Only the customer and professional associated with the quotation can participate.
- Negotiation is allowed until mutual agreement (BD-08).
- The final agreed amount must be stored separately in BookingConnections.

# 12. Booking Connection Table

## 12.1 BookingConnections

Represents the connection between a customer and a selected professional for a particular service request.

This table is critical to ServiceHub's sequential selection model.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Booking connection ID |
| ServiceRequestId | BIGINT | FK | Related request |
| QuotationId | BIGINT | FK | Selected quotation |
| FinalAgreedAmount | DECIMAL(18,2) | NOT NULL | Final negotiated amount |
| Status | NVARCHAR(30) | NOT NULL | Booking connection status |
| AcceptedAtUtc | DATETIME2 | NOT NULL | Acceptance timestamp |
| CancelledAtUtc | DATETIME2 | NULL | Cancellation timestamp |
| CompletedAtUtc | DATETIME2 | NULL | Completion timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed statuses:

- Pending
- AwaitingAppointment
- Confirmed
- Completed
- Cancelled
- Expired

The exact status definitions and transition rules remain pending approval.

Rules:

1. One ServiceRequest may have multiple historical BookingConnections.
2. Only one active BookingConnection may exist for a ServiceRequest at any given time.
3. A BookingConnection references one selected Quotation.
4. A cancelled BookingConnection does not automatically cancel the ServiceRequest.
5. Other valid quotations may remain available after a booking connection is cancelled.
6. The original quotation remains unchanged.
7. FinalAgreedAmount stores the amount mutually agreed upon.
8. Appointment confirmation and booking connection status must remain separate concepts.

Recommended SQL Server filtered unique index:

```sql
CREATE UNIQUE INDEX UX_BookingConnections_ActiveRequest
ON BookingConnections(ServiceRequestId)
WHERE Status IN ('Pending', 'AwaitingAppointment', 'Confirmed');
```

The status values in this example are provisional.

The final index predicate must match the approved definition of active BookingConnection statuses.

The backend must also use appropriate transactions and concurrency handling when accepting quotations.

# 13. Appointment Tables

## 13.1 AppointmentSlotProposals

Stores time slots proposed by professionals.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Slot proposal ID |
| BookingConnectionId | BIGINT | FK | Related booking |
| ProposedByProfessionalId | BIGINT | FK | Professional |
| ProposedStartUtc | DATETIME2 | NOT NULL | Proposed start |
| ProposedEndUtc | DATETIME2 | NOT NULL | Proposed end |
| Status | NVARCHAR(30) | NOT NULL | Proposal status |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed statuses:

- Proposed
- Selected
- Rejected
- Expired

The system must prevent invalid or overlapping selections according to approved scheduling rules.

## 13.2 Appointments

Stores the actual appointment selected for a BookingConnection.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Appointment ID |
| BookingConnectionId | BIGINT | FK, UNIQUE | Related booking |
| AppointmentSlotProposalId | BIGINT | FK | Selected slot |
| Status | NVARCHAR(30) | NOT NULL | Appointment status |
| StartAtUtc | DATETIME2 | NOT NULL | Appointment start |
| EndAtUtc | DATETIME2 | NOT NULL | Appointment end |
| ConfirmedAtUtc | DATETIME2 | NULL | Confirmation timestamp |
| CompletedAtUtc | DATETIME2 | NULL | Completion timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed appointment statuses:

- Scheduled
- Confirmed
- InProgress
- Completed
- Cancelled
- NoShow

Rules:

1. One BookingConnection has one Appointment in MVP.
2. Appointment status is independent of BookingConnection status.
3. Once an appointment is confirmed, the customer cannot cancel it in MVP (BD-09).
4. No rescheduling workflow in MVP.
5. No revisit workflow in MVP (BD-10).

The appointment status transition matrix must be approved before implementation.

# 14. Chat Table

## 14.1 ChatMessages

Stores messages exchanged between booking participants.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Message ID |
| BookingConnectionId | BIGINT | FK | Related booking |
| SenderUserId | UNIQUEIDENTIFIER | FK | Message sender |
| MessageText | NVARCHAR(4000) | NOT NULL | Message content |
| SentAtUtc | DATETIME2 | NOT NULL | Message timestamp |
| MessageType | NVARCHAR(30) | NOT NULL | Text or supported attachment type |

Rules:

- Messages belong to a BookingConnection.
- Only booking participants can access the chat.
- Chat becomes read-only after completion or cancellation (BD-12).
- Messages must not be physically overwritten during normal operation.
- SignalR provides real-time delivery, while SQL Server stores message history.

# 15. Notification Table

## 15.1 Notifications

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Notification ID |
| UserId | UNIQUEIDENTIFIER | FK | Recipient |
| Title | NVARCHAR(200) | NOT NULL | Notification title |
| Message | NVARCHAR(1000) | NOT NULL | Notification text |
| Type | NVARCHAR(50) | NOT NULL | Notification type |
| RelatedEntityType | NVARCHAR(50) | NULL | Related entity |
| RelatedEntityId | BIGINT | NULL | Related entity ID |
| IsRead | BIT | NOT NULL | Read status |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |
| ReadAtUtc | DATETIME2 | NULL | Read timestamp |

The related entity fields are polymorphic references and therefore cannot have a conventional foreign key to every possible entity.

They must be validated by application logic.

Notifications must be scoped to the authenticated recipient.

# 16. Payment Tables

## 16.1 Payments

Stores customer payment records.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Payment ID |
| BookingConnectionId | BIGINT | FK, NULL | Related booking, if applicable |
| ServiceRequestId | BIGINT | FK, NULL | Related request, if applicable |
| CustomerProfileId | BIGINT | FK | Paying customer |
| ProfessionalProfileId | BIGINT | FK, NULL | Receiving professional |
| PaymentType | NVARCHAR(30) | NOT NULL | Service or inspection fee |
| Amount | DECIMAL(18,2) | NOT NULL | Payment amount |
| PaymentMethod | NVARCHAR(30) | NOT NULL | Cash in MVP |
| Status | NVARCHAR(30) | NOT NULL | Payment status |
| PaidAtUtc | DATETIME2 | NULL | Payment timestamp |
| RecordedByUserId | UNIQUEIDENTIFIER | NULL | User recording payment |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed payment types:

- InspectionFee
- ServicePayment

Proposed statuses:

- Pending
- Paid
- Failed
- Reversed

The exact payment lifecycle requires approval.

## 16.2 PaymentAdjustments

Stores refunds, reversals and financial corrections without overwriting original payments.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Adjustment ID |
| PaymentId | BIGINT | FK | Original payment |
| AdjustmentType | NVARCHAR(30) | NOT NULL | Refund or reversal |
| Amount | DECIMAL(18,2) | NOT NULL | Adjustment amount |
| Reason | NVARCHAR(1000) | NOT NULL | Reason |
| Status | NVARCHAR(30) | NOT NULL | Adjustment status |
| ProcessedByUserId | UNIQUEIDENTIFIER | FK | Admin user |
| ProcessedAtUtc | DATETIME2 | NULL | Processing timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Proposed MVP recommendation:

- Full refunds and reversals only.
- No automated refund processing.
- No partial refunds unless explicitly approved.
- Original payment records remain unchanged.

This structure replaces the weaker approach of changing the original payment amount or status without preserving the adjustment history.

# 17. Commission Tables

## 17.1 CommissionRecords

Stores commission obligations generated from completed service bookings.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Commission record ID |
| BookingConnectionId | BIGINT | FK, UNIQUE | Related booking |
| ProfessionalProfileId | BIGINT | FK | Responsible professional |
| CommissionRate | DECIMAL(5,2) | NOT NULL | Commission percentage |
| CommissionBaseAmount | DECIMAL(18,2) | NOT NULL | Amount used for calculation |
| CommissionAmount | DECIMAL(18,2) | NOT NULL | Commission due |
| Status | NVARCHAR(30) | NOT NULL | Settlement status |
| GeneratedAtUtc | DATETIME2 | NOT NULL | Generation timestamp |
| SettledAtUtc | DATETIME2 | NULL | Settlement timestamp |

Confirmed business rule:

- Commission rate is 10%.
- Commission is tracked for cash payments.
- Professionals settle commission with ServiceHub in cash.
- No automatic collection (BD-11).
- Commission information is admin-only.

Pending design decision:

The exact commission calculation base must be approved. The current recommendation is 10% of the final agreed service amount, excluding inspection fees.

## 17.2 CommissionSettlements

Represents one cash settlement received from a professional.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Settlement ID |
| ProfessionalProfileId | BIGINT | FK | Settling professional |
| TotalAmount | DECIMAL(18,2) | NOT NULL | Total cash received |
| ReceivedByAdminUserId | UNIQUEIDENTIFIER | FK | Admin receiving payment |
| SettlementReference | NVARCHAR(100) | NULL | Internal reference |
| Notes | NVARCHAR(1000) | NULL | Notes |
| SettledAtUtc | DATETIME2 | NOT NULL | Settlement timestamp |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

## 17.3 SettlementAllocations

Connects commission settlements to commission records.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Allocation ID |
| CommissionSettlementId | BIGINT | FK | Settlement |
| CommissionRecordId | BIGINT | FK | Commission obligation |
| AllocatedAmount | DECIMAL(18,2) | NOT NULL | Amount allocated |
| CreatedAtUtc | DATETIME2 | NOT NULL | Creation timestamp |

Why this table is needed:

One cash settlement may cover multiple outstanding commission obligations.

One commission obligation may be settled through only the permitted allocation process.

The sum of allocations must not exceed the settlement amount or the remaining amount due for a commission record.

This structure replaces a direct one-to-one relationship between CommissionSettlement and CommissionRecord.

The recommendation to prohibit partial commission settlements is still pending approval.

# 18. Review Table

## 18.1 Reviews

Stores customer ratings and feedback.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Review ID |
| BookingConnectionId | BIGINT | FK, UNIQUE | Related booking |
| CustomerProfileId | BIGINT | FK | Reviewing customer |
| ProfessionalProfileId | BIGINT | FK | Reviewed professional |
| Rating | INT | NOT NULL | Rating value |
| Comment | NVARCHAR(2000) | NULL | Review text |
| CreatedAtUtc | DATETIME2 | NOT NULL | Submission timestamp |

Rules:

1. Only eligible customers can submit reviews.
2. A booking can have at most one review.
3. Reviews are immutable after submission (BD-13).
4. Reviews must be associated with completed bookings.
5. Rating validation must enforce the approved range, proposed as 1–5.

# 19. Audit Log Table

## 19.1 AuditLogs

Stores important administrative and financial activities.

| Column | Type | Constraints | Description |
|---|---|---|---|
| Id | BIGINT | PK | Audit ID |
| UserId | UNIQUEIDENTIFIER | FK, NULL | Actor |
| Action | NVARCHAR(100) | NOT NULL | Action performed |
| EntityType | NVARCHAR(100) | NOT NULL | Entity affected |
| EntityId | NVARCHAR(100) | NOT NULL | Affected record ID |
| OldValues | NVARCHAR(MAX) | NULL | Previous values |
| NewValues | NVARCHAR(MAX) | NULL | New values |
| IpAddress | NVARCHAR(45) | NULL | Request IP |
| CreatedAtUtc | DATETIME2 | NOT NULL | Event timestamp |

Rules:

- Audit logs must be append-only through normal application operations.
- Users must not be allowed to modify or delete audit records.
- Important administrative and financial operations must be logged (BD-14).
- Sensitive credentials, tokens and password hashes must never be stored in audit payloads.

# 20. Relationship and Cardinality Summary

| Parent | Child | Relationship |
|---|---|---|
| AspNetUsers | CustomerProfiles | One-to-zero-or-one |
| AspNetUsers | ProfessionalProfiles | One-to-zero-or-one |
| ProfessionalProfiles | ProfessionalServices | One-to-many |
| ServiceCategories | ProfessionalServices | One-to-many |
| CustomerProfiles | ServiceRequests | One-to-many |
| CustomerProfiles | ServiceLocations | One-to-many |
| ServiceRequests | Quotations | One-to-many |
| ProfessionalProfiles | Quotations | One-to-many |
| Quotations | InspectionRecords | One-to-zero-or-one |
| Quotations | NegotiationOffers | One-to-many |
| ServiceRequests | BookingConnections | One-to-many |
| Quotations | BookingConnections | One-to-many |
| BookingConnections | Appointments | One-to-zero-or-one |
| BookingConnections | ChatMessages | One-to-many |
| BookingConnections | Payments | One-to-many |
| Payments | PaymentAdjustments | One-to-many |
| BookingConnections | CommissionRecords | One-to-zero-or-one |
| CommissionSettlements | SettlementAllocations | One-to-many |
| CommissionRecords | SettlementAllocations | One-to-many |
| BookingConnections | Reviews | One-to-zero-or-one |

# 21. Critical Database Constraints

The following constraints are particularly important.

## 21.1 One Original Quotation Per Professional Per Request

```sql
CREATE UNIQUE INDEX UX_Quotations_Request_Professional
ON Quotations(ServiceRequestId, ProfessionalProfileId);
```

## 21.2 One Inspection Per Quotation

```sql
CREATE UNIQUE INDEX UX_InspectionRecords_Quotation
ON InspectionRecords(QuotationId);
```

## 21.3 One Appointment Per Booking Connection

```sql
CREATE UNIQUE INDEX UX_Appointments_BookingConnection
ON Appointments(BookingConnectionId);
```

## 21.4 One Review Per Booking Connection

```sql
CREATE UNIQUE INDEX UX_Reviews_BookingConnection
ON Reviews(BookingConnectionId);
```

## 21.5 One Commission Record Per Booking Connection

```sql
CREATE UNIQUE INDEX UX_CommissionRecords_BookingConnection
ON CommissionRecords(BookingConnectionId);
```

## 21.6 One Active Booking Connection Per Request

A filtered unique index should enforce the active booking restriction.

The exact status predicate must be aligned with the approved BookingConnection status model.

## 21.7 Valid Amounts

All financial amounts must be non-negative unless a specifically defined adjustment model requires otherwise.

CHECK constraints should be added for:

- Rating range.
- Positive or non-negative financial values.
- Valid experience values.
- Valid geographic coordinate ranges.
- Valid location ownership.
- Valid date ranges.

# 22. Important Database Design Decisions

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| DB-01 | Appointment statuses | Scheduled, Confirmed, InProgress, Completed, Cancelled, NoShow | Pending approval |
| DB-02 | Inspection count | One inspection per quotation | Pending approval |
| DB-03 | Commission calculation base | Final agreed service amount; exclude inspection fee | Pending approval |
| DB-04 | Partial commission settlements | No partial settlements | Pending approval |
| DB-05 | One settlement covering multiple commissions | Use SettlementAllocations | Pending approval |
| DB-06 | Refunds and reversals | Separate adjustment records; preserve original payment | Pending approval |
| DB-07 | Appointment count | One appointment per BookingConnection | Pending approval |
| DB-08 | Background processing | Database-backed ASP.NET Core BackgroundService | Pending approval |
| DB-09 | Profile model | One user may have both customer and professional profiles | Pending approval |
| DB-10 | Active booking constraint | One active BookingConnection per ServiceRequest | Pending approval |

These database recommendations do not replace the confirmed business decisions BD-01 to BD-15.

# 23. Background Processing and Database Fields

ServiceHub needs durable timestamps for background workflows.

The database should store:

| Workflow | Required Timestamp |
|---|---|
| Request expiry | ServiceRequests.ExpiresAtUtc |
| Quotation expiry | Quotations.ExpiresAtUtc |
| Inspection decision deadline | InspectionRecords.DecisionDeadlineUtc |
| Appointment reminder | Derived from appointment time and approved reminder rules |
| Booking action timeout | Relevant booking action deadline |
| Notification creation | Notifications.CreatedAtUtc |

Background jobs must:

1. Query records whose deadlines have passed.
2. Validate their current status before processing.
3. Update records using safe transactions.
4. Avoid processing the same event more than once.
5. Recover safely after application restart.
6. Create notifications where required.

The final background-job design must be documented in the implementation architecture.

# 24. Concurrency Requirements

Concurrency is important when multiple professionals submit quotations and customers accept one quotation.

Example:

A customer has multiple quotations for one request.

The customer accepts one quotation.

Two requests may reach the server nearly simultaneously because of duplicate clicks, browser retries or multiple active sessions.

The backend must guarantee:

- Only one active BookingConnection is created.
- Other valid quotations are not accidentally rejected.
- Financial records are not duplicated.
- Negotiation offers are not overwritten.
- Reviews cannot be duplicated.

Recommended mechanisms:

- SQL Server transactions.
- Unique indexes.
- EF Core concurrency tokens.
- Idempotency handling for sensitive operations where appropriate.

# 25. Data Retention and Deletion

Recommended MVP rules:

1. Do not physically delete completed booking records.
2. Preserve financial records.
3. Preserve original quotations.
4. Preserve reviews.
5. Preserve audit logs.
6. Preserve chat history according to the approved retention policy.
7. Use controlled deactivation for users and profiles where appropriate.
8. Handle personal-data deletion requests through a separately designed privacy workflow.

# 26. Pending Items Before Database Implementation

The following details must be finalized before creating EF Core migrations.

1. Final BookingConnection statuses and their active-state definitions.
2. Final Appointment status transition rules.
3. Whether one professional can submit more than one quotation for a request.
4. Whether inspection records must be created for every inspection-based quotation.
5. Exact commission calculation base.
6. Whether partial commission settlements are prohibited.
7. Whether one settlement can cover multiple commission obligations.
8. Exact refund and reversal rules.
9. Whether one account can hold both Customer and Professional profiles.
10. Exact user information professionals can access before and after booking.
11. Payment recording and verification responsibilities.
12. Whether the proposed one-appointment-per-booking rule is final.

# 27. Final Database Design Principles

The ServiceHub database must preserve the following principles:

- Multiple professionals can submit quotations for one request.
- A customer evaluates quotations sequentially.
- Only one active BookingConnection exists per request.
- Rejected quotations and cancelled booking connections remain distinguishable.
- Original quotations are immutable.
- Negotiation history is preserved.
- Inspection-fee credit is calculated accurately.
- Booking and appointment lifecycles remain independent.
- Payments and commissions are separate financial concepts.
- Cash commission settlements are auditable.
- Reviews remain immutable.
- Important administrative and financial actions are recorded.
- No duplicate-request detection is required in MVP.

**Document Status:** Proposed – Pending Review and Approval.

**Next Document:** Entity Status and Transition Matrix.