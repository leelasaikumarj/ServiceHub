# ServiceHub – API Authorization Matrix

## Phase 3 customer request authorization

| Operation | Anonymous | Customer | Professional-only | Admin |
|---|---|---|---|---|
| Create, list, read or cancel own service requests | 401 | Allowed for own CustomerProfile requests | 403 | 403 unless also Customer |
| Read or cancel another customer's request | 401 | 404 | 403 | 403 unless also Customer and owner |

The controller requires the Customer policy. Application queries resolve the owner from the
validated JWT `oid` claim and include that owner in request reads and updates. The API does not
accept a `CustomerProfileId`; another customer's request is indistinguishable from a missing ID.

## Phase 2 implemented authorization

| Operation | Anonymous / Customer | Professional | Admin |
|---|---|---|---|
| Read active catalogue | Allowed | Allowed | Allowed |
| Manage categories and services | Denied | Denied | Allowed |
| Manage own professional services | Denied | Allowed | Only with Professional role |
| Manage another professional's services | Denied | Denied | Denied |

Professional profile ownership is looked up from the authenticated JWT `oid`, equal to `sub`
on newly issued tokens. Existing tokens without `oid` need a new login for these endpoints.
The project has no established admin provisioning mechanism; public registration cannot
assign Admin.

**Document:** API Authorization Matrix  
**Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Project:** ServiceHub  
**Purpose:** Define API-level permissions, resource ownership, role restrictions, and access-control requirements.

---

# 1. Purpose

This document defines the authorization rules for all ServiceHub API endpoints.

Authentication establishes who the user is.

Authorization determines what the authenticated user is permitted to do.

ServiceHub must enforce authorization at three levels:

1. Role-based authorization.
2. Resource ownership authorization.
3. Business-state authorization.

A user must not gain access to another user's information simply by changing an ID in an API request.

All authorization checks must be performed on the backend. Frontend restrictions alone are insufficient.

# 2. User Roles

ServiceHub uses three primary roles.

| Role | Description |
|---|---|
| Customer | Creates service requests, evaluates quotations, negotiates, books professionals and submits reviews. |
| Professional | Manages professional services, discovers relevant requests, submits quotations and provides services. |
| Admin | Manages platform operations, users, categories, financial records and audit information. |

## 2.1 Multiple Profiles

A single user account may have both:

- Customer profile.
- Professional profile.

This is a proposed database and identity design that must be approved before implementation.

A user must be able to switch between customer and professional contexts without creating separate login accounts.

The backend must verify that the relevant profile exists and is active before allowing profile-specific operations.

## 2.2 Admin Permissions

Admin permissions must be explicitly separated from customer and professional permissions.

Admin access must not be granted merely because a user is authenticated.

Administrative operations must be protected using an Admin role and appropriate audit logging.

# 3. Authorization Principles

Every protected API must follow these principles.

### 3.1 Authentication

- JWT authentication is required for protected APIs.
- Public APIs must be explicitly identified.
- Expired or invalid tokens must be rejected.
- The backend must obtain the authenticated user ID from validated claims.

### 3.2 Resource Ownership

A user can access or modify only resources they own or are explicitly authorized to access.

Examples:

- A customer can view their own service requests.
- A professional can view quotations they submitted.
- A customer can view quotations associated with their requests.
- A professional cannot modify another professional's quotation.
- A customer cannot view another customer's private request.

### 3.3 Role Authorization

Every endpoint must specify its permitted roles.

### 3.4 Business-State Authorization

Even if a user owns a resource, an operation may be forbidden because of the resource's current status.

Examples:

- A quotation cannot be modified after submission.
- A completed booking's chat cannot accept new messages.
- A confirmed appointment cannot be cancelled by the customer in MVP.
- An immutable review cannot be edited.

### 3.5 Field-Level Authorization

Sensitive information must not be returned to unauthorized users.

Examples:

- Commission information is admin-only.
- Internal administrative notes are not visible to customers or professionals.
- Other users' private profile information must not be exposed unnecessarily.

# 4. Public API Authorization

The following endpoints may be accessible without authentication.

| Endpoint | Method | Permission | Notes |
|---|---|---|---|
| `/api/v1/auth/register` | POST | Public | User registration |
| `/api/v1/auth/login` | POST | Public | User login |
| `/api/v1/auth/refresh` | POST | Public with valid refresh credential | Subject to refresh-token design approval |
| `/api/v1/categories` | GET | Public | Active service categories |
| `/api/v1/categories/{id}` | GET | Public | Public category details |
| `/api/v1/health` | GET | Public or restricted by deployment configuration | Health check |

All other APIs require authentication unless explicitly approved otherwise.

# 5. Authentication and Profile Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/auth/me` | GET | Customer, Professional, Admin | Authenticated user only |
| `/auth/logout` | POST | Customer, Professional, Admin | Own session/token |
| `/profiles/customer` | POST | Authenticated user | Create own customer profile |
| `/profiles/customer` | GET | Customer | Own profile |
| `/profiles/customer` | PUT | Customer | Update own profile |
| `/profiles/professional` | POST | Authenticated user | Create own professional profile |
| `/profiles/professional` | GET | Professional | Own profile |
| `/profiles/professional` | PUT | Professional | Update own profile |
| `/profiles/professional/verification` | GET | Professional | Own verification status |
| `/profiles/professional/verification` | PUT | Admin | Update verification status |

Rules:

1. Users cannot create profiles for another user.
2. Users cannot change their own role by submitting a role field.
3. Role assignment must be controlled by trusted backend logic.
4. Users cannot modify their own verification status.
5. Admin-only profile verification changes must be audited.
6. Users cannot deactivate or modify another user's account through profile APIs.

# 6. Professional Services Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/professional-services` | POST | Professional | Create own service listing |
| `/professional-services` | GET | Professional | View own listings |
| `/professional-services/{id}` | GET | Professional, Customer, Admin | Owner, public discovery rules or Admin |
| `/professional-services/{id}` | PUT | Professional | Owner only |
| `/professional-services/{id}` | DELETE | Professional | Owner only, subject to business restrictions |
| `/professional-services/search` | GET | Customer | Search active professional listings |
| `/admin/professional-services` | GET | Admin | Administrative listing access |

Rules:

- Professionals can manage only their own service listings.
- Customers can see only information intended for public discovery.
- Internal verification information must not be exposed through public service listings.
- Admin may inspect all listings.

# 7. Service Location Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/locations` | POST | Customer, Professional | Create own location |
| `/locations` | GET | Customer, Professional | View own saved locations |
| `/locations/{id}` | GET | Customer, Professional | Owner only |
| `/locations/{id}` | PUT | Customer, Professional | Owner only |
| `/locations/{id}` | DELETE | Customer, Professional | Owner only |

Rules:

- Customers manage their own service locations.
- Professionals manage their own business/service locations.
- A professional can access the selected service location for an authorized request only when required for quotation or booking activities.
- The system must not expose unrelated customer saved locations.

# 8. Service Request Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/requests` | POST | Customer | Create own request |
| `/requests` | GET | Customer | View own requests |
| `/requests/{id}` | GET | Customer, Professional, Admin | Owner, authorized professional or Admin |
| `/requests/{id}` | PUT | Customer | Owner, subject to request state |
| `/requests/{id}` | DELETE | Customer | Owner, subject to business rules |
| `/requests/discover` | GET | Professional | Discover eligible active requests |
| `/admin/requests` | GET | Admin | View all requests |

Rules:

1. A customer can access only their own requests.
2. Professionals may discover requests that are active and eligible for professional participation.
3. Professionals must not access unrelated private customer profile information.
4. A professional must not modify a customer's request.
5. Request ownership must be verified using the authenticated user's ID.
6. Request status must be checked before updates.
7. Multiple professionals may access the same eligible request for quotation submission.
8. Multiple requests created by the same customer must remain independently accessible and tracked.

**Important:** Request discovery must return only the information necessary for professionals to evaluate the service request. Exact customer contact details and private information must not be exposed prematurely.

# 9. Quotation Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/requests/{id}/quotations` | POST | Professional | Submit own quotation for eligible request |
| `/requests/{id}/quotations` | GET | Customer, Professional | Customer owning request or professional viewing own quotation |
| `/quotations/{id}` | GET | Customer, Professional, Admin | Authorized request owner, quotation owner or Admin |
| `/quotations/{id}/accept` | POST | Customer | Customer owning associated request |
| `/quotations/{id}/reject` | POST | Customer | Customer owning associated request |
| `/admin/quotations` | GET | Admin | Administrative access |

Rules:

1. Professionals can submit quotations only for eligible requests.
2. Professionals can view and manage only quotations they submitted.
3. Customers can view quotations submitted against their own requests.
4. Customers cannot access quotations belonging to other customers' requests.
5. Professionals cannot view or modify another professional's quotation.
6. Original submitted quotations are immutable.
7. Negotiation must not overwrite the original quotation.
8. Only the customer who owns the request can accept or reject its quotations.
9. Quotation acceptance must check whether the quotation is still valid.
10. The backend must enforce the one-active-booking-connection-per-request rule.

## 9.1 Phase 4 Implemented Endpoints

| Endpoint | Method | Allowed Role | Owner/eligibility rule |
|---|---|---|---|
| `/api/v1/professional/requests` | GET | Professional | Active ProfessionalProfile; active matching ProfessionalServices association |
| `/api/v1/professional/requests/{id}` | GET | Professional | Matching association and eligible Open/unexpired request |
| `/api/v1/professional/requests/{id}/quotation-status` | GET | Professional | Matching association; quote status is filtered to the same professional |
| `/api/v1/professional/quotations` | POST | Professional | Eligible request; no duplicate original quotation; cannot own the request as a customer |
| `/api/v1/professional/quotations` | GET | Professional | Quotations owned by the authenticated professional |
| `/api/v1/professional/quotations/{id}` | GET | Professional | Quotation owner only |
| `/api/v1/professional/quotations/summary` | GET | Professional | Counts for the authenticated professional |
| `/api/v1/customer/quotations` | GET | Customer | Only quotations against requests owned by the authenticated customer |
| `/api/v1/customer/quotations/{id}` | GET | Customer | Only when the associated request belongs to the authenticated customer; otherwise 404 |
| `/api/v1/customer/quotations/summary` | GET | Customer | Counts only for requests owned by the authenticated customer |
| `/api/v1/customer/quotations/{id}/accept` | POST | Customer | Owner only; request open, quotation submitted and unexpired; one accepted quotation per request |
| `/api/v1/customer/quotations/{id}/reject` | POST | Customer | Owner only; request open, quotation submitted and unexpired |
| `/api/v1/customer/quotations/{id}/decide-later` | POST | Customer | Owner only; completed inspection and positive fee required |
| `/api/v1/customer/quotations/{id}/inspection-payment/mark-paid` | POST | Customer | Owner only; records a customer's report, does not mark the fee Paid |
| `/api/v1/professional/quotations/{id}/inspection-payment/confirm` | POST | Professional | Professional who owns the quotation; only an AwaitingConfirmation fee |

Professional request and quotation views omit address line, landmark and contact details except for
the professional currently assigned to the inspection. They may show the customer-entered general
locality, city, state, PIN and precise coordinates. Coordinates can identify a precise address;
free-text descriptions and locality must not include private details. Customers can view their own
complete location. Customer quotation reads are owner-scoped. Decision and inspection-payment writes
derive ownership from the authenticated user; the API does not accept a customer profile ID.
Inspection payment confirmation is restricted to the professional who owns the quotation.
11. Admin can inspect quotation records but must not silently modify their original amounts.

# 10. Inspection Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/quotations/{id}/inspection` | POST | Professional | Professional who owns the quotation |
| `/quotations/{id}/inspection` | GET | Customer, Professional | Request owner or quotation owner |
| `/inspections/{id}` | GET | Customer, Professional, Admin | Authorized participants or Admin |
| `/inspections/{id}/decision` | POST | Customer | Customer owning the request |

Rules:

- Only the professional associated with the quotation can submit its inspection details.
- Only the customer who owns the request can make the inspection decision.
- A professional cannot decide on behalf of a customer.
- Inspection fee and credit calculations must be performed on the backend.
- The customer cannot alter the inspection fee or credit amount by submitting modified request values.
- Inspection records must not be accessible to unrelated users.
- The seven-day inspection decision period must be enforced by backend timestamps and status checks.

# 11. Negotiation Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/quotations/{id}/negotiations` | POST | Customer, Professional | Authorized participants |
| `/quotations/{id}/negotiations` | GET | Customer, Professional | Authorized participants |
| `/negotiations/{id}` | GET | Customer, Professional | Authorized participants |
| `/negotiations/{id}/respond` | POST | Customer, Professional | Intended negotiation participant |

Rules:

1. Only the customer owning the request and the professional who submitted the quotation can negotiate.
2. Unrelated professionals cannot access negotiation history.
3. Unrelated customers cannot access negotiation history.
4. Negotiation is allowed until mutual agreement under the approved MVP rules.
5. Original quotations remain immutable.
6. The backend must validate the negotiation state before accepting an offer or response.
7. Negotiation history must remain accessible to authorized participants according to the retention policy.

# 12. Booking Connection Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/bookings` | POST | Customer | Initiate booking for own request, if this endpoint is retained |
| `/bookings/{id}` | GET | Customer, Professional, Admin | Booking participants or Admin |
| `/bookings/{id}/cancel` | POST | Customer, Professional, Admin | Subject to approved cancellation rules |
| `/admin/bookings` | GET | Admin | View all booking connections |

**API design note:** The API Specification and API Workflow Specification currently describe quotation acceptance as creating a BookingConnection, while also listing a separate booking creation endpoint.

Before implementation, choose one canonical operation.

Recommended approach:

`POST /quotations/{id}/accept`

This operation should atomically validate acceptance and create the BookingConnection. Avoid maintaining a second operation that can create duplicate booking connections.

Rules:

1. Only the customer who owns the request can initiate acceptance.
2. Only one active BookingConnection may exist per ServiceRequest.
3. The professional must be the owner of the accepted quotation.
4. Other valid quotations must remain available according to the sequential selection rules.
5. Cancelling a booking connection must not automatically cancel the entire service request.
6. When the connection is cancelled under BD-07, its associated quotation must be marked Cancelled, not Rejected.
7. Confirmed appointments cannot be cancelled by the customer in MVP, according to BD-09.
8. Admin access must be audited.

# 13. Appointment Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/bookings/{id}/appointment-slots` | POST | Professional | Professional in booking connection |
| `/bookings/{id}/appointment-slots` | GET | Customer, Professional | Booking participants |
| `/appointments/{id}` | GET | Customer, Professional, Admin | Booking participants or Admin |
| `/appointments/{id}/confirm` | POST | Customer | Customer in booking connection |
| `/appointments/{id}/status` | PUT | Professional, Admin | Assigned professional or authorized Admin |

Rules:

- Only the assigned professional can propose appointment slots.
- Only the customer in the booking connection can select/confirm an appointment.
- A customer cannot confirm an appointment for another customer.
- A professional cannot confirm on behalf of a customer.
- Appointment status changes must follow the approved transition matrix.
- Confirmed appointment cancellation restrictions must be enforced.
- Admin corrections must be audited.

# 14. Chat and SignalR Authorization

Chat is associated with a BookingConnection.

## 14.1 REST APIs

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/bookings/{id}/messages` | GET | Customer, Professional | Booking participants |
| `/bookings/{id}/messages` | POST | Customer, Professional | Booking participants and active chat |

## 14.2 SignalR

The SignalR hub must authenticate connections using the user's JWT.

Rules:

1. Only authenticated users may connect to protected chat functionality.
2. A user can join a booking chat only if they are a participant in that BookingConnection.
3. Customers cannot join another customer's booking chat.
4. Professionals cannot join another professional's booking chat.
5. Admin access to chat content must be explicitly authorized and audited where applicable.
6. The backend must verify booking participation before accepting messages.
7. Messages must be stored in the database.
8. Chat becomes read-only after booking completion or cancellation, according to BD-12.
9. Users cannot bypass read-only restrictions by sending messages directly through SignalR.
10. Clients cannot assign themselves to arbitrary SignalR groups.

# 15. Payment Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/bookings/{id}/payments` | POST | Customer, Professional | Authorized booking participants; payment recording rules apply |
| `/bookings/{id}/payments` | GET | Customer, Professional | Authorized booking participants |
| `/payments/{id}` | GET | Customer, Professional, Admin | Related customer, related professional where appropriate, or Admin |
| `/payments/{id}/adjustments` | POST | Admin | Authorized administrative correction |
| `/admin/payments` | GET | Admin | All payment records |

Rules:

1. Customers must not access payment records belonging to unrelated bookings.
2. Professionals must not access unrelated customer payment information.
3. Payment amounts must be calculated and validated by the backend.
4. The customer must not be allowed to mark a payment as completed merely by submitting a status field.
5. Payment records must preserve their history.
6. Refunds and reversals must use separate adjustment records according to the approved financial design.
7. Original payment records must not be overwritten.
8. Admin financial corrections must be audited.
9. Cash payment confirmation rules must be finalized before implementation.

# 16. Commission Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/commissions` | GET | Admin | View commission records |
| `/commissions/{id}` | GET | Admin | View commission details |
| `/commissions/settlements` | POST | Admin | Record settlement |
| `/commissions/settlements` | GET | Admin | View settlements |
| `/commissions/settlements/{id}` | GET | Admin | View settlement details |
| `/professional/commissions/summary` | GET | Professional | Own commission summary, only if approved for professional visibility |

Rules:

1. Commission information is admin-only under the current confirmed business rule.
2. Customers must never see commission amounts.
3. Professionals must not see other professionals' commission records.
4. Commission generation must be based on backend calculations.
5. Professionals settle commissions with ServiceHub in cash.
6. The platform must not expose internal commission information in customer-facing APIs.
7. All settlements must be auditable.
8. A professional-facing commission summary must not be implemented unless the business requirement is explicitly approved.

# 17. Review and Rating Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/bookings/{id}/review` | POST | Customer | Customer in completed booking |
| `/professionals/{id}/reviews` | GET | Customer, Professional | Public review information |
| `/reviews/{id}` | GET | Customer, Professional, Admin | Public or authorized access |
| `/reviews/{id}` | PUT | Not permitted in MVP | Reviews immutable |
| `/reviews/{id}` | DELETE | Not permitted in MVP | Reviews immutable |
| `/admin/reviews` | GET | Admin | Administrative review access |

Rules:

- Only the customer associated with a completed booking may submit its review.
- A customer cannot submit a review for a booking they do not own.
- A review cannot be edited after submission.
- A review cannot be deleted by its author through the normal API.
- Administrative moderation or removal must be separately specified if required.
- Duplicate reviews for the same booking must be prevented.

# 18. Notifications Authorization

| Endpoint | Method | Allowed Role | Authorization Rule |
|---|---|---|---|
| `/notifications` | GET | Customer, Professional | Own notifications |
| `/notifications/{id}/read` | POST | Customer, Professional | Own notification |
| `/notifications/read-all` | POST | Customer, Professional | Own notifications |
| `/admin/notifications` | GET | Admin | Administrative notification access |

Rules:

- Users can view only their own notifications.
- Users cannot mark another user's notification as read.
- Notification content must not expose confidential information.
- Notifications must be generated by trusted backend workflows.
- Notification IDs must be checked against the authenticated user's ID.

# 19. Admin Authorization Matrix

| Operation | Admin | Customer | Professional |
|---|---|---|---|
| View all users | Yes | No | No |
| View all service requests | Yes | No | No |
| View all quotations | Yes | No | No |
| Manage service categories | Yes | No | No |
| Verify professionals | Yes | No | No |
| View all bookings | Yes | No | No |
| View all payment records | Yes | No | No |
| View commission records | Yes | No | No |
| Record commission settlements | Yes | No | No |
| View audit logs | Yes | No | No |
| Manage platform configuration | Yes | No | No |
| Modify another user's profile | Only through explicitly authorized admin workflows | No | No |

Admin operations must be protected and audited.

# 20. Field-Level Data Visibility

The following rules apply to API response DTOs.

| Information | Customer | Professional | Admin |
|---|---|---|---|
| Own profile | Full permitted details | Full permitted details | Yes |
| Other customer's private profile | No | No, except specifically authorized booking details | Yes |
| Public professional profile | Yes | Yes | Yes |
| Professional verification documents | No | Own permitted documents/status | Yes |
| Service request details | Own requests | Eligible discovery/authorized requests | Yes |
| Original quotation | Own request quotations | Own quotations | Yes |
| Negotiation history | Own negotiations | Own negotiations | Yes |
| Booking information | Own bookings | Own bookings | Yes |
| Booking chat | Own booking chat | Own booking chat | Only with explicit administrative authorization |
| Payment details | Own relevant payment details | Own relevant payment details | Yes |
| Commission records | No | No under current policy | Yes |
| Internal audit logs | No | No | Yes |
| Internal admin notes | No | No | Yes |

The API must use dedicated response DTOs rather than returning complete database entities.

# 21. Backend Implementation Requirements

## 21.1 Role-Based Authorization

Use ASP.NET Core authorization policies.

Examples:

- CustomerOnly
- ProfessionalOnly
- AdminOnly
- AuthenticatedUser

Role checks should be applied consistently through controllers or endpoint authorization policies.

## 21.2 Resource-Based Authorization

Some permissions cannot be determined from the role alone.

For example:

A customer may be allowed to access a ServiceRequest only if the authenticated user owns that request.

A professional may access a Quotation only if they submitted it.

Implement resource-based authorization or equivalent application-layer ownership checks.

## 21.3 Application-Layer Validation

Every operation that accesses a protected resource must verify:

1. The resource exists.
2. The authenticated user is authorized.
3. The user's profile is active.
4. The resource belongs to the expected request or booking.
5. The current business state permits the operation.

## 21.4 Database Protection

Database queries must be scoped to the authenticated user wherever appropriate.

Example:

Do not retrieve every customer request and filter them in the frontend.

Instead, query requests using the authenticated customer's ID.

## 21.5 SignalR Protection

SignalR authorization must apply the same resource ownership rules as REST APIs.

Group membership must be assigned by the server only after validating booking participation.

# 22. Security and Error Handling

The API should return consistent responses.

| Situation | Expected HTTP Status |
|---|---|
| No authentication token | 401 Unauthorized |
| Invalid or expired token | 401 Unauthorized |
| Authenticated user lacks required role | 403 Forbidden |
| Resource does not exist | 404 Not Found |
| Resource belongs to another user | 404 Not Found or 403 Forbidden, according to the approved disclosure policy |
| Operation violates business rules | 400 Bad Request or 409 Conflict |
| Duplicate active booking connection | 409 Conflict |

Recommended security practice:

Return 404 for unauthorized resource lookups when revealing the resource's existence would expose private information.

Do not expose database IDs, internal stack traces, SQL errors, or sensitive implementation details in error responses.

# 23. Authorization Testing Requirements

The following scenarios must be tested.

| Test | Expected Result |
|---|---|
| Customer accesses own request | Allowed |
| Customer accesses another customer's request | Denied |
| Professional discovers eligible request | Allowed |
| Professional modifies customer request | Denied |
| Professional accesses own quotation | Allowed |
| Professional accesses another professional's quotation | Denied |
| Customer accesses quotation for own request | Allowed |
| Customer accesses quotation for another customer's request | Denied |
| Customer accepts quotation for own request | Allowed if business conditions are satisfied |
| Customer accepts quotation for another request | Denied |
| Unrelated user joins booking chat | Denied |
| Booking participant sends message while chat is active | Allowed |
| Booking participant sends message after chat becomes read-only | Denied |
| Customer accesses own payment | Allowed |
| Customer accesses unrelated payment | Denied |
| Professional accesses commission records | Denied under current policy |
| Customer accesses commission records | Denied |
| Admin accesses commission records | Allowed |
| Customer modifies submitted review | Denied |
| User accesses another user's notification | Denied |
| Non-admin accesses audit logs | Denied |

# 24. Pending Decisions

The following items require confirmation before implementation.

| ID | Decision | Current Recommendation |
|---|---|---|
| AUTH-01 | Can one account have both Customer and Professional profiles? | Yes |
| AUTH-02 | Can professionals see customer contact information before booking? | No; reveal only when needed for an authorized booking |
| AUTH-03 | Can Admin access private chat content? | Only through explicitly authorized and audited administrative workflows |
| AUTH-04 | Can professionals see commission summaries? | No, unless separately approved |
| AUTH-05 | Can Admin modify completed financial records? | Only through separate adjustment records; preserve originals |
| AUTH-06 | Should unauthorized resource lookups return 403 or 404? | Prefer 404 when resource existence is sensitive |
| AUTH-07 | Can a customer cancel a booking before appointment confirmation? | Must follow the approved booking cancellation rules |
| AUTH-08 | Can Admin suspend or deactivate a user? | Recommended, with audit logging |
| AUTH-09 | Which professional verification states permit quotation submission? | Must be defined before implementation |
| AUTH-10 | What exact customer information is visible to a professional after booking? | Define the minimum required fields |

These recommendations must not be treated as confirmed business decisions until approved.

# 25. Final Authorization Rule

Every protected ServiceHub operation must pass all applicable checks:

1. Authentication.
2. Role authorization.
3. Resource ownership.
4. Profile eligibility.
5. Business-state validation.
6. Field-level visibility.
7. Audit requirements, where applicable.

No API must rely only on frontend visibility or a user-supplied ID to determine authorization.

**Document Status:** Proposed – Pending Review and Approval.

**Next Document:** Database ER Diagram and Data Dictionary.