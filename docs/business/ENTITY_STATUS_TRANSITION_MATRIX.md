# ServiceHub – Entity Status and Transition Matrix

## Phase 3 implemented service request lifecycle

| Current | Next | Actor/process | Condition |
|---|---|---|---|
| New | Open | Customer request creation | Customer profile and active service/category resolved |
| Open | Cancelled | Owning customer | Request is not expired |
| Open | Closed | Expiry worker | Persisted expiry is due; update is atomic and idempotent |

Closed and Cancelled requests remain stored and cannot be cancelled again. ServiceRequest status
does not represent quotation, booking or appointment state. Those relationship-aware transition
guards are deferred until those modules exist.

## Phase 2 catalogue status

An Admin can activate or deactivate categories and services. A Professional can activate or
deactivate their own service association; reactivation requires both the service and its
category to be active. Deactivation does not delete associated records or automatically
change their stored status. Public catalogue reads hide inactive services and services in
inactive categories.

**Document:** Entity Status & Transition Matrix  
**Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Project:** ServiceHub

---

# 1. Purpose

This document defines the lifecycle and status transitions of all major ServiceHub entities.

It establishes:

- Available statuses for each entity.
- Initial status.
- Permitted status transitions.
- Who can trigger each transition.
- Conditions required for transitions.
- Related entity updates.
- Automatic transitions performed by background processing.
- Invalid transitions that must be rejected.

The backend must enforce all transitions.

Frontend controls must not be treated as the source of truth for status changes.

# 2. Core Lifecycle Principles

ServiceHub uses separate lifecycles for different business entities.

The following principles must always be maintained:

1. A ServiceRequest can receive multiple quotations.
2. Rejecting one quotation must not reject other quotations.
3. A customer can proceed with only one active BookingConnection per ServiceRequest at a time.
4. A BookingConnection is separate from its Appointment.
5. Cancelling a BookingConnection must not automatically cancel the entire ServiceRequest.
6. Original quotations must remain immutable.
7. Negotiation history must be preserved.
8. Payments and commissions must maintain independent financial records.
9. Reviews cannot be modified after submission.
10. Chat becomes read-only after booking completion or cancellation.
11. All important administrative and financial changes must be auditable.

# 3. Service Request Lifecycle

## 3.1 Entity

`ServiceRequest`

## 3.2 Proposed statuses

| Status | Meaning |
|---|---|
| Open | Request is available for professional responses. |
| InProgress | Request has entered an active workflow. |
| Completed | Service associated with the request has been completed. |
| Closed | Request has been manually or automatically closed. |
| Expired | Request expired without progressing further. |

These are proposed statuses and require approval.

## 3.3 Transition Matrix

| Current Status | Next Status | Triggered By | Condition |
|---|---|---|---|
| Open | InProgress | System | First valid workflow progression, as defined by approved rules |
| Open | Closed | Customer/System | Valid closure condition |
| Open | Expired | Background Service | Expiry reached |
| InProgress | Completed | System/authorized workflow | Service completion confirmed |
| InProgress | Closed | System/Admin | Approved closure condition |
| Completed | None | — | Terminal state |
| Closed | None | — | Terminal state |
| Expired | None | — | Terminal state |

## 3.4 Business Rules

1. A customer can create multiple independent requests.
2. A request without quotations remains active for seven days and then auto-closes according to BD-04.
3. A request with valid quotations must not be expired merely because seven days have passed without a quotation.
4. Request expiry must be checked against the actual business rule, not simply the creation date.
5. Rejecting a quotation does not change the request status.
6. Cancelling a BookingConnection does not automatically close the request.
7. A request must remain available for other valid quotations according to the sequential selection rules.
8. Duplicate request detection is not implemented in MVP (BD-15).

**Important:** The distinction between `Closed` and `Expired` is proposed. BD-04 specifies automatic closure after seven days without a quotation; whether the database should use `Closed` or `Expired` must be finalized.

# 4. Quotation Lifecycle

## 4.1 Entity

`Quotation`

## 4.2 Proposed statuses

| Status | Meaning |
|---|---|
| Submitted | Professional submitted an original quotation. |
| Negotiating | Customer and professional are negotiating. |
| Accepted | Customer accepted the quotation. |
| Rejected | Customer rejected the quotation. |
| Cancelled | Associated booking connection was cancelled under BD-07. |
| Expired | Quotation validity period ended. |

## 4.3 Transition Matrix

| Current Status | Next Status | Triggered By | Condition |
|---|---|---|---|
| Submitted | Negotiating | Customer/Professional | Negotiation begins |
| Submitted | Accepted | Customer | Customer accepts quotation |
| Submitted | Rejected | Customer | Customer rejects quotation |
| Submitted | Expired | Background Service | Quotation validity ends |
| Submitted | Cancelled | System | Associated booking cancellation, where applicable |
| Negotiating | Accepted | Customer | Mutual agreement reached and customer accepts |
| Negotiating | Rejected | Customer | Customer rejects quotation |
| Negotiating | Expired | Background Service | Validity period ends |
| Negotiating | Cancelled | System | Associated booking cancellation, where applicable |
| Accepted | None | — | Terminal state |
| Rejected | None | — | Terminal state |
| Cancelled | None | — | Terminal state |
| Expired | None | — | Terminal state |

## 4.4 Business Rules

1. Multiple professionals can submit quotations for one ServiceRequest.
2. One professional can submit at most one original quotation per request under the proposed database design.
3. Original quotation details are immutable (BD-03).
4. Negotiation must create separate negotiation records.
5. A quotation remains valid until the earlier of its seven-day expiry or completion (BD-06).
6. Rejecting one quotation must not affect other quotations.
7. If a booking connection is cancelled, the associated quotation is marked Cancelled, not Rejected (BD-07).
8. The original quotation amount must never be overwritten by a negotiated amount.

## 4.5 Phase 4 Implemented Lifecycle

- Submitted quotations are original immutable offers.
- Submitted quotations become Expired through the database-backed one-minute expiry processor
  when `ExpiresAt` is reached.
- Cancelled and Rejected statuses are retained for later workflow transitions; Phase 4 does not
  expose customer acceptance, rejection, negotiation or booking transitions.
- One Submitted original quotation is allowed per professional profile and service request.
- Multiple professional profiles may submit quotations for the same request.
9. Only the customer owning the request can accept or reject its quotations.

# 5. Inspection Lifecycle

## 5.1 Entity

`InspectionRecord`

## 5.2 Proposed statuses

| Status | Meaning |
|---|---|
| Pending | Inspection information is available and customer decision is pending. |
| AcceptedImmediately | Customer accepts the quotation immediately after inspection. |
| DecideLater | Customer chooses to decide later and pays the inspection fee. |
| AcceptedAfterDelay | Customer accepts within the permitted seven-day period. |
| Rejected | Customer rejects the quotation after inspection. |
| Expired | Customer decision period ends without acceptance. |

## 5.3 Transition Matrix

| Current Status | Next Status | Triggered By | Condition |
|---|---|---|---|
| Pending | AcceptedImmediately | Customer | Immediate acceptance |
| Pending | DecideLater | Customer | Customer chooses Decide Later |
| Pending | Rejected | Customer | Customer rejects after inspection |
| DecideLater | AcceptedAfterDelay | Customer | Acceptance within seven days |
| DecideLater | Rejected | Customer | Customer rejects within decision period |
| DecideLater | Expired | Background Service | Seven-day deadline passes |
| AcceptedImmediately | None | — | Terminal state |
| AcceptedAfterDelay | None | — | Terminal state |
| Rejected | None | — | Terminal state |
| Expired | None | — | Terminal state |

## 5.4 Financial Rules

These are confirmed business rules.

### Immediate acceptance

- Customer accepts the quotation immediately.
- Customer pays the quoted repair amount.
- No separate inspection fee is collected.

### Decide Later

- Customer chooses Decide Later.
- Customer pays the inspection fee.
- Professional leaves.
- Customer has seven days to decide.

### Acceptance within seven days

If the customer accepts after paying the inspection fee:

`Final Customer Payment = Quotation Amount - (50% × Inspection Fee)`

### Rejection

- Customer pays the inspection fee.
- The process ends.

## 5.5 Important Restrictions

1. Inspection fee collection must follow BD-02.
2. The inspection credit must be calculated by the backend.
3. The inspection fee must not be collected twice.
4. The seven-day deadline must be enforced using UTC timestamps.
5. Expired inspection decisions must not be accepted through normal customer APIs.
6. The original inspection and quotation details must be preserved.

**Pending:** The exact payment timing, handling of unpaid inspection fees, and whether an inspection record is created before or after the customer makes a decision need final approval.

# 6. Negotiation Offer Lifecycle

## 6.1 Entity

`NegotiationOffer`

## 6.2 Proposed statuses

| Status | Meaning |
|---|---|
| Pending | Awaiting response |
| Accepted | Offer accepted |
| Rejected | Offer rejected |
| Withdrawn | Offer withdrawn by its creator before response |
| Superseded | Replaced by a newer offer |

## 6.3 Transition Matrix

| Current Status | Next Status | Triggered By |
|---|---|---|
| Pending | Accepted | Intended recipient |
| Pending | Rejected | Intended recipient |
| Pending | Withdrawn | Offer creator, if withdrawal is allowed |
| Pending | Superseded | System, when a replacement offer is validly created |
| Accepted | None | — |
| Rejected | None | — |
| Withdrawn | None | — |
| Superseded | None | — |

## 6.4 Business Rules

1. Negotiation is allowed until mutual agreement (BD-08).
2. Only the customer and professional associated with the quotation can negotiate.
3. Every offer must be stored independently.
4. Original quotations must remain unchanged.
5. The agreed amount must be stored separately in the BookingConnection.
6. A negotiation offer must not independently create a BookingConnection.
7. The final acceptance operation must verify the latest valid agreement.

**Pending:** Whether users can withdraw pending offers and whether the system automatically supersedes earlier offers require approval.

# 7. Booking Connection Lifecycle

## 7.1 Entity

`BookingConnection`

## 7.2 Proposed statuses

| Status | Meaning |
|---|---|
| Pending | Customer has accepted a quotation and booking connection is being established. |
| AwaitingAppointment | Waiting for appointment scheduling or confirmation. |
| Confirmed | Booking is confirmed under the approved confirmation rules. |
| Completed | Service has been completed. |
| Cancelled | Booking connection has been cancelled. |
| Expired | Booking connection expired under an approved timeout rule. |

## 7.3 Transition Matrix

| Current Status | Next Status | Triggered By | Condition |
|---|---|---|---|
| Pending | AwaitingAppointment | System | Booking connection successfully created |
| Pending | Cancelled | Authorized participant/System | Approved cancellation condition |
| Pending | Expired | Background Service | Approved booking timeout |
| AwaitingAppointment | Confirmed | System | Appointment confirmation conditions satisfied |
| AwaitingAppointment | Cancelled | Authorized participant/System | Approved cancellation condition |
| AwaitingAppointment | Expired | Background Service | Approved timeout |
| Confirmed | Completed | System | Service completion recorded |
| Confirmed | Cancelled | Admin/System | Only through explicitly approved exceptional workflow |
| Completed | None | — | Terminal state |
| Cancelled | None | — | Terminal state |
| Expired | None | — | Terminal state |

## 7.4 Business Rules

1. A request can have multiple historical BookingConnections.
2. Only one active BookingConnection may exist for a request.
3. Accepting a quotation creates a BookingConnection through the canonical acceptance operation.
4. A cancelled connection does not cancel the entire request.
5. Other valid quotations remain available according to the approved sequential-selection workflow.
6. The associated quotation becomes Cancelled when the booking connection is cancelled under BD-07.
7. Once an appointment is confirmed, the customer cannot cancel the booking in MVP (BD-09).
8. No revisit or service-guarantee workflow is included (BD-10).

**Pending:** Exact BookingConnection statuses, cancellation permissions before appointment confirmation, and timeout consequences require approval.

# 8. Appointment Lifecycle

## 8.1 Entity

`Appointment`

## 8.2 Proposed statuses

| Status | Meaning |
|---|---|
| Scheduled | Appointment is scheduled but not yet confirmed under the proposed model. |
| Confirmed | Customer has confirmed the appointment. |
| InProgress | Service has started. |
| Completed | Service has finished. |
| Cancelled | Appointment has been cancelled under an authorized workflow. |
| NoShow | A participant failed to attend, according to approved rules. |

## 8.3 Transition Matrix

| Current Status | Next Status | Triggered By | Condition |
|---|---|---|---|
| Scheduled | Confirmed | Customer/System | Confirmation conditions satisfied |
| Scheduled | Cancelled | Authorized participant/System | Approved cancellation rule |
| Scheduled | NoShow | Authorized workflow | Approved no-show rule |
| Confirmed | InProgress | Professional/System | Service starts |
| Confirmed | Cancelled | Admin/System | Exceptional authorized workflow |
| Confirmed | NoShow | Authorized workflow | Approved no-show rule |
| InProgress | Completed | Professional/authorized workflow | Service completion recorded |
| Completed | None | — | Terminal state |
| Cancelled | None | — | Terminal state |
| NoShow | None | — | Terminal state |

## 8.4 Business Rules

1. Professional proposes appointment slots.
2. Customer selects an appointment slot.
3. Appointment and BookingConnection must remain separate entities.
4. Confirmed appointments cannot be cancelled by customers in MVP (BD-09).
5. No rescheduling workflow is included in MVP.
6. One appointment per BookingConnection is the current database recommendation.
7. No revisit workflow is included in MVP (BD-10).

**Pending:** Final appointment status transitions, who records service completion, and how NoShow is established require approval.

# 9. Appointment Slot Proposal Lifecycle

## 9.1 Entity

`AppointmentSlotProposal`

Proposed statuses:

- Proposed
- Selected
- Rejected
- Expired

| Current Status | Next Status | Triggered By |
|---|---|---|
| Proposed | Selected | Customer |
| Proposed | Rejected | Customer |
| Proposed | Expired | Background Service |

Rules:

- Only the professional in the BookingConnection can propose slots.
- Only the customer in that BookingConnection can select a slot.
- Invalid or expired slots must not be selectable.
- The system must not create multiple appointments for one BookingConnection under the proposed MVP design.

**Pending:** Whether the customer may keep multiple proposed slots open simultaneously and whether selecting one automatically rejects the others.

# 10. Payment Lifecycle

## 10.1 Entity

`Payment`

Proposed statuses:

- Pending
- Paid
- Failed
- Reversed

| Current Status | Next Status | Triggered By |
|---|---|---|
| Pending | Paid | Authorized payment-recording workflow |
| Pending | Failed | Authorized payment-recording workflow |
| Paid | Reversed | Authorized financial adjustment workflow |
| Failed | None | — |
| Reversed | None | — |

## 10.2 Business Rules

1. MVP supports cash payments.
2. Payment records must be preserved.
3. Financial amounts must be calculated on the backend.
4. Payment status cannot be changed directly by an unauthorized user.
5. Refunds and reversals must preserve the original payment.
6. Administrative financial changes must be audited.

**Pending:** Who confirms cash payment, exact payment timing, and whether failed payments are needed in a cash-only MVP.

# 11. Payment Adjustment Lifecycle

## 11.1 Entity

`PaymentAdjustment`

Proposed statuses:

- Pending
- Approved
- Rejected
- Processed

| Current Status | Next Status | Triggered By |
|---|---|---|
| Pending | Approved | Admin |
| Pending | Rejected | Admin |
| Approved | Processed | Authorized financial workflow |
| Rejected | None | — |
| Processed | None | — |

Rules:

- Original payment records must not be overwritten.
- Adjustments require a reason.
- Adjustments must be audited.
- Full refunds and reversals are the current MVP recommendation.
- Partial refunds remain outside the proposed scope unless approved.

# 12. Commission Record Lifecycle

## 12.1 Entity

`CommissionRecord`

Proposed statuses:

- Pending
- Due
- PartiallySettled
- Settled
- Reversed

| Current Status | Next Status | Triggered By |
|---|---|---|
| Pending | Due | System | Commission obligation generated |
| Due | Settled | Admin | Full cash settlement recorded |
| Due | PartiallySettled | Admin | Only if partial settlements are approved |
| PartiallySettled | Settled | Admin | Remaining amount settled |
| Due | Reversed | Admin/System | Authorized financial correction |
| Settled | Reversed | Admin | Exceptional audited correction |

Rules:

1. Commission rate is 10%.
2. Commission is tracked for cash payments (BD-11).
3. Professionals settle commission in cash.
4. No automatic collection is implemented.
5. Commission information is admin-only.
6. Commission generation and settlement must be independently recorded.
7. Commission records must not be deleted to hide an outstanding obligation.

**Pending:** Commission base, generation trigger, partial settlement rules and reversal behavior.

# 13. Commission Settlement Lifecycle

## 13.1 Entity

`CommissionSettlement`

Proposed statuses:

- Recorded
- Verified
- Reversed

| Current Status | Next Status | Triggered By |
|---|---|---|
| Recorded | Verified | Admin | Cash receipt verified |
| Recorded | Reversed | Admin | Incorrect settlement entry |
| Verified | Reversed | Admin | Exceptional audited correction |

Rules:

- Settlement records represent cash received by ServiceHub.
- One settlement may allocate amounts to multiple commission obligations if that design is approved.
- Allocations must not exceed outstanding commission amounts.
- Settlement records must be auditable.
- A settlement must not be deleted after verification.

# 14. Chat Message Lifecycle

## 14.1 Entity

`ChatMessage`

Chat messages do not require a complex business status lifecycle.

Proposed states:

- Sent
- Delivered
- Read

These delivery states are optional for MVP.

The important restriction is the BookingConnection chat state.

| BookingConnection Status | Chat Permission |
|---|---|
| Pending | Depends on approved chat activation rule |
| AwaitingAppointment | Active if chat activation rule is satisfied |
| Confirmed | Active |
| Completed | Read-only |
| Cancelled | Read-only |
| Expired | Read-only |

Rules:

- Only booking participants can access chat.
- Messages must be stored persistently.
- Chat history becomes read-only after completion or cancellation (BD-12).
- SignalR must enforce the same authorization rules as REST APIs.

**Pending:** Whether chat starts immediately after BookingConnection creation or only after appointment confirmation.

# 15. Review Lifecycle

## 15.1 Entity

`Review`

Proposed status:

- Submitted

A review has no normal update or deletion transition.

Rules:

1. Only an eligible customer can submit a review.
2. A review must belong to a completed BookingConnection.
3. A booking can have at most one review.
4. Reviews are immutable (BD-13).
5. Administrative moderation, if required, must be separately defined.

# 16. Professional Verification Lifecycle

## 16.1 Entity

`ProfessionalProfile`

Proposed verification states:

- Pending
- Verified
- Rejected
- Suspended

| Current Status | Next Status | Triggered By |
|---|---|---|
| Pending | Verified | Admin |
| Pending | Rejected | Admin |
| Verified | Suspended | Admin |
| Rejected | Pending | Professional/Admin, if resubmission is permitted |
| Suspended | Verified | Admin, after review |

Rules:

- Professionals cannot verify themselves.
- Only authorized Admin users can change verification status.
- Verification changes must be audited.
- The ability to submit quotations while Pending or Rejected must be explicitly defined.

# 17. Notification Lifecycle

## 17.1 Entity

`Notification`

Proposed states:

- Unread
- Read

| Current Status | Next Status | Triggered By |
|---|---|---|
| Unread | Read | Recipient |
| Read | None | — |

Rules:

- Users can read only their own notifications.
- Notifications are generated by trusted backend workflows.
- Marking a notification as read must not change the underlying business entity's status.

# 18. User Account Lifecycle

Proposed account states:

- Active
- Locked
- Suspended
- Deactivated

Account suspension and deactivation are administrative capabilities that require final approval.

Authentication must reject accounts that are not permitted to access the platform.

# 19. Cross-Entity Transition Rules

This section defines important changes that affect multiple entities.

## 19.1 Customer Accepts a Quotation

When a customer accepts a quotation:

1. Validate request ownership.
2. Validate quotation ownership and status.
3. Validate quotation expiry.
4. Validate negotiation agreement, if negotiation occurred.
5. Verify no active BookingConnection exists for the request.
6. Create the BookingConnection.
7. Store the final agreed amount.
8. Update the accepted quotation status.
9. Preserve all other valid quotations.
10. Commit the operation transactionally.

## 19.2 Customer Rejects a Quotation

When a customer rejects a quotation:

1. Validate request ownership.
2. Validate quotation status.
3. Change only the selected quotation to Rejected.
4. Preserve all other quotations.
5. Do not close the ServiceRequest.
6. Notify the professional.

## 19.3 Booking Connection Is Cancelled

When a BookingConnection is cancelled:

1. Update the BookingConnection status.
2. Update its associated quotation to Cancelled.
3. Preserve the original quotation.
4. Preserve negotiation history.
5. Do not automatically cancel the ServiceRequest.
6. Preserve other valid quotations according to their expiry rules.
7. Update the appointment if an authorized transition requires it.
8. Make chat read-only.
9. Generate required notifications.
10. Record important actions in AuditLogs.

The exact cancellation permissions and timing remain pending approval.

## 19.4 Booking Is Completed

The completion workflow must:

1. Validate appointment status.
2. Record service completion.
3. Update BookingConnection status.
4. Apply the approved ServiceRequest completion rule.
5. Close quotation validity at completion, where applicable.
6. Generate the appropriate payment records.
7. Generate the commission obligation according to the approved financial rules.
8. Make chat read-only.
9. Allow eligible review submission.
10. Generate notifications.

The exact actor responsible for confirming completion remains pending.

# 20. Background Processing Transitions

The background service may perform the following transitions.

| Workflow | Entity | Trigger | Required Action |
|---|---|---|---|
| Request expiry | ServiceRequest | Seven days without quotations | Automatically close request |
| Quotation expiry | Quotation | Earlier of expiry or completion | Mark Expired when appropriate |
| Inspection expiry | InspectionRecord | Seven-day decision deadline | Mark Expired |
| Booking timeout | BookingConnection | Approved deadline reached | Apply approved timeout transition |
| Appointment reminders | Appointment | Approved reminder time | Generate notification |
| Pending action timeout | BookingConnection/Appointment | Approved deadline reached | Apply approved timeout rule |

Background processing requirements:

- Use UTC timestamps.
- Recheck current status before modifying records.
- Avoid duplicate processing.
- Use transactions for related updates.
- Maintain restart-safe execution.
- Generate audit records where required.

The exact one-hour reminder and three-hour timeout rules must be tied to a specific triggering event before implementation.

# 21. Invalid Transitions

The backend must reject the following operations:

1. Reopening a rejected quotation.
2. Modifying an original submitted quotation.
3. Accepting an expired quotation.
4. Creating a second active BookingConnection for the same request.
5. Cancelling a confirmed appointment through a customer API.
6. Editing a completed review.
7. Editing a financial record directly to change its historical value.
8. Sending messages after chat becomes read-only.
9. Accessing a transition using an unrelated user account.
10. Reversing a financial record without an authorized adjustment workflow.

# 22. Pending Decisions

| ID | Decision | Status |
|---|---|---|
| ST-01 | Final ServiceRequest statuses | Pending |
| ST-02 | Exact request closure versus expiry representation | Pending |
| ST-03 | Final Quotation statuses | Pending |
| ST-04 | Whether quotation rejection is always terminal | Pending |
| ST-05 | Exact InspectionRecord creation timing | Pending |
| ST-06 | Final NegotiationOffer transitions | Pending |
| ST-07 | Final BookingConnection statuses | Pending |
| ST-08 | Who can cancel before appointment confirmation | Pending |
| ST-09 | Exact booking timeout behavior | Pending |
| ST-10 | Final Appointment transition matrix | Pending |
| ST-11 | Who records service completion | Pending |
| ST-12 | Exact NoShow handling | Pending |
| ST-13 | Who confirms cash payment | Pending |
| ST-14 | Commission generation trigger | Pending |
| ST-15 | Partial commission settlement support | Pending |
| ST-16 | Chat activation timing | Pending |
| ST-17 | Professional verification eligibility | Pending |

# 23. Implementation Requirements

Before implementing status logic:

1. Define status enums in the Domain layer.
2. Define valid transitions in domain/application services.
3. Prevent direct status modification from generic update endpoints.
4. Use dedicated commands for business transitions.
5. Validate the authenticated user's permissions.
6. Validate the current entity status.
7. Use transactions for cross-entity transitions.
8. Use concurrency handling for sensitive operations.
9. Generate notifications after successful transitions.
10. Record important administrative and financial actions.
11. Add unit and integration tests for every permitted and prohibited transition.

# 24. Final Development Rule

ServiceHub must use explicit business operations rather than allowing users to submit arbitrary status values.

For example:

Preferred:

`POST /quotations/{id}/accept`

Avoid:

`PUT /quotations/{id}` with an arbitrary status supplied by the client.

The backend must determine the next valid status based on the operation, current state, authenticated user and business rules.

**Document Status:** Proposed – Pending Review and Approval.

**Next Document:** Business Validation Rules.