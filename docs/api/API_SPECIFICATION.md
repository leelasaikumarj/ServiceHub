# ServiceHub – API Specification

## Development Swagger UI

In Development, Swagger UI is available at `http://localhost:5298/swagger` and its OpenAPI
document at `/openapi/v1.json`. Use **Authorize** with a JWT access token to call protected
operations. Anonymous operations remain accessible without a token. Swagger UI and the
document are not exposed in Production.

### Development Admin provisioning

Development startup requires `Admin:Email`, `Admin:Password`, `Admin:FullName`, and
`Admin:PhoneNumber` from user secrets or environment variables. The phone number must be
unique. A missing or invalid setting stops startup. An existing account with the configured
email must already have the Admin role; it is never promoted or given a new password.
An existing Admin account is left unchanged, so its current password may differ from the
configured password. Provisioning does not run in Production.

To configure the values locally from PowerShell without placing the password in the command
line, run this from the repository root:

```powershell
$password = Read-Host 'Admin password' -AsSecureString
$passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($password)
try {
    $settings = @{
        'Admin:Email' = Read-Host 'Admin email'
        'Admin:FullName' = Read-Host 'Admin full name'
        'Admin:PhoneNumber' = Read-Host 'Admin phone number'
        'Admin:Password' = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
    }
    $settings | ConvertTo-Json -Compress | dotnet user-secrets set --project backend\ServiceHub.API
} finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer)
    Remove-Variable settings, password -ErrorAction SilentlyContinue
}
```

User Secrets are stored unencrypted on the local machine and are for Development only.
After starting the API, use `/api/v1/auth/login` in Swagger to obtain an access token,
select **Authorize**, and enter the token without the `Bearer` prefix.

## Phase 2 implemented catalogue endpoints

All paths start with `/api/v1`. Public GET routes are `/service-categories`,
`/service-categories/{id}`, `/services` and `/services/{id}`. The service list accepts
`categoryId`. Lists use `pageNumber` and `pageSize` (default 10, maximum 100) and return
`items`, `pageNumber`, `pageSize` and `totalRecords`.

Category `imageUrl` can be an HTTP(S) URL or a local `/images/...` path. Local category
images are served by the API; the frontend resolves their paths against its configured API
origin and displays a placeholder if an image is unavailable.

Admin policy: GET/POST `/admin/service-categories` and `/admin/services`, PUT
`/admin/service-categories/{id}` and `/admin/services/{id}`, and PATCH each resource's
`/{id}/status`. The admin service list accepts `categoryId`.

Professional policy: GET/POST `/professional/services`, GET/PUT
`/professional/services/{id}` and PATCH `/professional/services/{id}/status`. The list
accepts `categoryId` and `serviceId`. Ownership is resolved from the signed `oid` claim,
never from a supplied profile ID. New tokens retain `sub` and add `oid`, both containing the
same Identity user ID. Previously issued tokens still work for Phase 1, but must be replaced
by signing in again before accessing these new professional endpoints.

Category names are required and at most 100 characters; descriptions are at most 500.
Service names and descriptions are at most 100 and 1000 characters; image URLs at most 500.
Professional-service descriptions are at most 1000 characters and experience is 0–100
whole years. New associations and reactivation require an active service and category.
Duplicate names or associations return 409; missing or non-owned resources return 404;
invalid inputs return 400. Catalogue endpoints have a 120-request-per-minute per-IP limit
and writes have a 16 KiB request-body limit.

## Phase 3 customer service requests

All operations below require the Customer role. Ownership is resolved from the authenticated
JWT `oid` claim to the caller's `CustomerProfile`; no customer/profile owner ID is accepted from
the client.

| Method | Path | Behavior |
|---|---|---|
| POST | `/api/v1/customer/service-requests` | Create an Open request; returns 201 |
| GET | `/api/v1/customer/service-requests` | List the caller's requests |
| GET | `/api/v1/customer/service-requests/{id}` | Read one owned request; non-owned IDs return 404 |
| PATCH | `/api/v1/customer/service-requests/{id}/cancel` | Cancel an owned Open request; invalid/repeated transitions return 409 |

Creation accepts `serviceId`, `description` (1–3000 characters), `requestType`
(`KnownProblem` or `NeedsInspection`), `requiresInspection`, `addressLine` (1–500 characters),
`latitude` (-90 to 90), and `longitude` (-180 to 180). The service and category must both be
active. Each request stores its location as an address/coordinate snapshot; saved locations,
Photon geocoding and map selection are deferred. Lists accept `pageNumber` (default 1),
`pageSize` (default 10, maximum 100) and an optional `status` (`Open`, `Closed`, `Cancelled`).
Requests expire seven days after creation. A database-backed worker checks every minute and
closes due Open requests. Supporting image upload, quotation/booking relationships, and the
future expiry exclusions for those relationships are not implemented in this phase.

**Document Version:** 1.0
**Status:** Proposed – Pending Review and Approval
**Project:** ServiceHub
**Backend:** ASP.NET Core Web API
**Frontend:** React + TypeScript
**Database:** Microsoft SQL Server
**ORM:** Entity Framework Core
**Authentication:** ASP.NET Core Identity + JWT
**Real-Time Communication:** SignalR
**API Style:** RESTful APIs

---

# 1. Introduction

## 1.1 Purpose

This document defines the REST API contract for the ServiceHub application.

It describes how the frontend communicates with the backend and how different application modules interact.

The API specification covers:

- Authentication and authorization.
- User profiles.
- Service categories.
- Professional services.
- Location management.
- Professional discovery.
- Service request management.
- Quotation management.
- Inspection workflows.
- Quotation negotiation.
- Booking management.
- Appointment management.
- Real-time chat.
- Payments.
- Commission management.
- Notifications.
- Reviews and ratings.
- Administrative operations.
- Audit logs.

## 1.2 API Design Principles

The following principles will be followed:

1. Use RESTful resource-oriented endpoints.
2. Use appropriate HTTP methods.
3. Use DTOs instead of directly exposing database entities.
4. Validate incoming requests on the backend.
5. Apply role-based authorization.
6. Return consistent response structures.
7. Use pagination for list endpoints.
8. Maintain proper error handling.
9. Use asynchronous operations.
10. Keep business logic outside controllers.
11. Maintain financial and administrative audit records.
12. Use SignalR for real-time communication where appropriate.

---

# 2. Base API Configuration

## 2.1 Base URL

Development:

```text
https://localhost:{port}/api/v1
```

Production:

```text
https://api.servicehub.com/api/v1
```

The production domain is illustrative and must be configured during deployment.

## 2.2 API Versioning

All REST endpoints will initially use:

```text
/api/v1/
```

Future API versions can be introduced without immediately breaking existing clients.

## 2.3 Supported HTTP Methods

| Method | Purpose                                       |
| ------ | --------------------------------------------- |
| GET    | Retrieve resources                            |
| POST   | Create resources or execute supported actions |
| PUT    | Replace/update a resource                     |
| PATCH  | Partially update a resource                   |
| DELETE | Delete a resource where deletion is permitted |

Historical financial records, reviews and audit records must not be physically deleted through ordinary API operations.

---

# 3. Authentication and Authorization

## 3.1 Authentication Mechanism

ASP.NET Core Identity will manage user accounts.

JWT will be used for authenticating API requests.

After successful login, the backend returns an access token.

The frontend sends the token through the Authorization header.

Example:

```http
Authorization: Bearer <access_token>
```

## 3.2 User Roles

The proposed application roles are:

| Role         | Responsibilities                                                        |
| ------------ | ----------------------------------------------------------------------- |
| Customer     | Create requests, receive quotations, negotiate and book services        |
| Professional | Manage professional profile, discover requests and submit quotations    |
| Admin        | Manage users, services, financial records and administrative operations |

A user may have both Customer and Professional profiles under one identity account.

Role/profile selection and switching behavior must be finalized during authentication design.

---

# 4. Standard API Response Structure

## 4.1 Successful Response

Example:

```json
{
  "success": true,
  "message": "Request processed successfully",
  "data": {
    "id": 101,
    "status": "Active"
  },
  "errors": null
}
```

## 4.2 Error Response

Example:

```json
{
  "success": false,
  "message": "Validation failed",
  "data": null,
  "errors": [
    {
      "field": "amount",
      "message": "Amount must be greater than zero"
    }
  ]
}
```

## 4.3 HTTP Status Codes

| Status Code | Meaning                                  |
| ----------- | ---------------------------------------- |
| 200         | Successful request                       |
| 201         | Resource created                         |
| 204         | Successful request without response body |
| 400         | Bad request or validation failure        |
| 401         | Unauthorized                             |
| 403         | Forbidden                                |
| 404         | Resource not found                       |
| 409         | Business rule conflict                   |
| 422         | Semantically invalid operation, if used  |
| 500         | Internal server error                    |

The backend must use consistent status codes and error structures.

---

# 5. Common Pagination and Filtering

List APIs should support pagination.

Example:

```http
GET /api/v1/service-requests?pageNumber=1&pageSize=10
```

Standard parameters:

| Parameter  | Description             |
| ---------- | ----------------------- |
| pageNumber | Current page            |
| pageSize   | Number of records       |
| sortBy     | Sorting field           |
| sortOrder  | Ascending or descending |

Example response:

```json
{
  "success": true,
  "data": {
    "items": [],
    "pageNumber": 1,
    "pageSize": 10,
    "totalRecords": 45,
    "totalPages": 5
  }
}
```

---

# 6. Authentication APIs

Base path:

`/api/v1/auth`

| Method | Endpoint           | Description                             | Access                           |
| ------ | ------------------ | --------------------------------------- | -------------------------------- |
| POST   | `/register`        | Register a new user                     | Public                           |
| POST   | `/login`           | Authenticate user                       | Public                           |
| POST   | `/refresh-token`   | Refresh access token                    | Authenticated/refresh credential |
| POST   | `/logout`          | End session or revoke refresh token     | Authenticated                    |
| POST   | `/forgot-password` | Request password reset                  | Public                           |
| POST   | `/reset-password`  | Reset password                          | Public with valid reset token    |
| POST   | `/verify-email`    | Verify email address                    | Public with valid token          |
| GET    | `/me`              | Retrieve authenticated user information | Authenticated                    |

## 6.1 Register

`POST /api/v1/auth/register`

Request:

```json
{
  "fullName": "Sample User",
  "email": "user@example.com",
  "phoneNumber": "9876543210",
  "password": "StrongPassword123!",
  "profileType": "Customer"
}
```

Response:

```json
{
  "success": true,
  "message": "Registration successful",
  "data": {
    "userId": "USER-GUID",
    "email": "user@example.com",
    "profileType": "Customer"
  }
}
```

Validation:

- Email must be valid.
- Password must meet configured password requirements.
- Phone number must be valid.
- Duplicate email registration must be prevented.
- Profile type must be supported.

## 6.2 Login

`POST /api/v1/auth/login`

Request:

```json
{
  "email": "user@example.com",
  "password": "StrongPassword123!"
}
```

Response:

```json
{
  "success": true,
  "message": "Login successful",
  "data": {
    "accessToken": "JWT_TOKEN",
    "expiresAt": "2026-12-22T12:00:00Z",
    "user": {
      "userId": "USER-GUID",
      "email": "user@example.com",
      "roles": ["Customer"],
      "profiles": ["Customer"]
    }
  }
}
```

The actual refresh-token handling strategy must be finalized during authentication implementation.

---

# 7. User Profile APIs

Base path:

`/api/v1/profiles`

| Method | Endpoint                     | Description                       | Access        |
| ------ | ---------------------------- | --------------------------------- | ------------- |
| GET    | `/me`                        | Retrieve own profiles             | Authenticated |
| POST   | `/customer`                  | Create customer profile           | Authenticated |
| GET    | `/customer`                  | Retrieve own customer profile     | Customer      |
| PUT    | `/customer`                  | Update customer profile           | Customer      |
| POST   | `/professional`              | Create professional profile       | Authenticated |
| GET    | `/professional`              | Retrieve own professional profile | Professional  |
| PUT    | `/professional`              | Update professional profile       | Professional  |
| PATCH  | `/professional/availability` | Update professional availability  | Professional  |
| GET    | `/professionals/{id}`        | View professional profile         | Authenticated |

Business rules:

- One identity account may have both profiles.
- Each user can have at most one profile of each type.
- Users can update only their own profiles.
- Administrative verification must be handled separately.

---

# 8. Service Category APIs

Base path:

`/api/v1/service-categories`

| Method | Endpoint       | Description                  | Access |
| ------ | -------------- | ---------------------------- | ------ |
| GET    | `/`            | List active categories       | Public |
| GET    | `/{id}`        | Retrieve category details    | Public |
| POST   | `/`            | Create category              | Admin  |
| PUT    | `/{id}`        | Update category              | Admin  |
| PATCH  | `/{id}/status` | Activate/deactivate category | Admin  |

Example category response:

```json
{
  "serviceCategoryId": 1,
  "name": "Electrical Services",
  "description": "Electrical repair and installation services",
  "isActive": true
}
```

---

# 9. Professional Service APIs

Base path:

`/api/v1/professional-services`

| Method | Endpoint                         | Description                           | Access        |
| ------ | -------------------------------- | ------------------------------------- | ------------- |
| POST   | `/`                              | Add a service category offered        | Professional  |
| GET    | `/my-services`                   | List own services                     | Professional  |
| PUT    | `/{id}`                          | Update offered service                | Professional  |
| DELETE | `/{id}`                          | Remove offered service association    | Professional  |
| GET    | `/professional/{professionalId}` | List services offered by professional | Authenticated |

Business rules:

- Professionals can offer multiple service categories.
- A professional cannot create duplicate associations for the same category.
- Inactive categories cannot be newly associated.

---

# 10. Location APIs

Base path:

`/api/v1/locations`

| Method | Endpoint        | Description                           | Access        |
| ------ | --------------- | ------------------------------------- | ------------- |
| POST   | `/`             | Save a location                       | Authenticated |
| GET    | `/my-locations` | List own saved locations              | Authenticated |
| GET    | `/{id}`         | Retrieve location details             | Owner/Admin   |
| PUT    | `/{id}`         | Update location                       | Owner         |
| DELETE | `/{id}`         | Remove saved location where permitted | Owner         |

Example request:

```json
{
  "addressLine": "Madhapur",
  "city": "Hyderabad",
  "state": "Telangana",
  "postalCode": "500081",
  "latitude": 17.4483,
  "longitude": 78.3915
}
```

Location search and geocoding can be handled by an external geocoding provider.

The backend must validate the coordinates and associate the selected location with the authenticated user.

---

# 11. Professional Discovery APIs

Base path:

`/api/v1/professionals`

| Method | Endpoint         | Description                    | Access        |
| ------ | ---------------- | ------------------------------ | ------------- |
| GET    | `/search`        | Search professionals           | Authenticated |
| GET    | `/{id}`          | Retrieve professional details  | Authenticated |
| GET    | `/{id}/services` | Retrieve professional services | Authenticated |
| GET    | `/{id}/reviews`  | Retrieve professional reviews  | Public        |

Example search:

```http
GET /api/v1/professionals/search?categoryId=1&latitude=17.4483&longitude=78.3915&minRating=4&pageNumber=1&pageSize=10
```

Supported filters:

- Service category.
- Price, where an indicative price exists.
- Experience.
- Rating.
- Location.
- Distance.

Default sorting:

Nearest professionals first.

Distance calculation:

Straight-line geographic distance is sufficient for the MVP.

---

# 12. Service Request APIs

Base path:

`/api/v1/service-requests`

| Method | Endpoint       | Description                                 | Access          |
| ------ | -------------- | ------------------------------------------- | --------------- |
| POST   | `/`            | Create service request                      | Customer        |
| GET    | `/my-requests` | Retrieve own requests                       | Customer        |
| GET    | `/{id}`        | Retrieve request details                    | Authorized user |
| PUT    | `/{id}`        | Update permitted request details            | Customer        |
| POST   | `/{id}/close`  | Close request where permitted               | Customer        |
| GET    | `/available`   | Retrieve requests available to professional | Professional    |
| GET    | `/admin`       | Retrieve all requests                       | Admin           |

## 12.1 Create Service Request

`POST /api/v1/service-requests`

Request:

```json
{
  "serviceCategoryId": 1,
  "serviceLocationId": 101,
  "title": "Water leakage in kitchen",
  "description": "There is leakage near the kitchen sink",
  "attachments": []
}
```

Response:

```json
{
  "success": true,
  "message": "Service request created successfully",
  "data": {
    "serviceRequestId": 501,
    "requestStatus": "Active",
    "createdAt": "2026-12-22T08:00:00Z",
    "expiresAt": "2026-12-29T08:00:00Z"
  }
}
```

Business rules:

- Only customers can create service requests.
- A customer can create multiple requests.
- Similar or duplicate requests are not automatically detected.
- Each request has its own lifecycle.
- A request without quotations expires after seven days.
- Request expiry must not incorrectly cancel an existing booking connection.

---

# 13. Quotation APIs

Base path:

`/api/v1/quotations`

| Method | Endpoint               | Description                        | Access                  |
| ------ | ---------------------- | ---------------------------------- | ----------------------- |
| POST   | `/`                    | Submit original quotation          | Professional            |
| GET    | `/{id}`                | Retrieve quotation details         | Authorized participants |
| GET    | `/request/{requestId}` | Retrieve quotations for a request  | Customer                |
| GET    | `/my-quotations`       | Retrieve professional's quotations | Professional            |
| POST   | `/{id}/reject`         | Reject quotation                   | Customer                |
| POST   | `/{id}/accept`         | Proceed with selected quotation    | Customer                |
| POST   | `/{id}/cancel`         | Cancel quotation when permitted    | Authorized workflow     |

## 13.1 Submit Quotation

`POST /api/v1/quotations`

Request:

```json
{
  "serviceRequestId": 501,
  "amount": 2500.00,
  "description": "Repair kitchen sink leakage and replace damaged pipe"
}
```

Response:

```json
{
  "success": true,
  "message": "Quotation submitted successfully",
  "data": {
    "quotationId": 801,
    "serviceRequestId": 501,
    "professionalProfileId": 301,
    "originalAmount": 2500.00,
    "quotationStatus": "Submitted",
    "submittedAt": "2026-12-22T09:00:00Z",
    "expiresAt": "2026-12-29T09:00:00Z"
  }
}
```

Business rules:

- Only eligible professionals can submit quotations.
- A professional can submit only one original quotation for a request.
- Multiple professionals can submit quotations for the same request.
- Original quotation amounts cannot be overwritten.
- Quotations expire after seven days or upon completion, whichever occurs first.

## 13.2 Phase 4 Professional Discovery and Quotation APIs

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/api/v1/professional/requests` | Professional | List eligible open requests matching the professional's active service associations. Supports paging and filters. |
| GET | `/api/v1/professional/requests/{id}` | Professional | Retrieve an eligible request and any quotation already submitted by this professional. |
| GET | `/api/v1/professional/requests/{id}/quotation-status` | Professional | Retrieve the professional's quotation status for an eligible request. |
| POST | `/api/v1/professional/requests/{id}/inspection-assignment` | Professional | Atomically claim an available inspection-required request. |
| POST | `/api/v1/professional/requests/{id}/inspection-assignment/complete` | Assigned professional | Record inspection completion for the caller's active assignment. |
| POST | `/api/v1/professional/quotations` | Professional | Submit one original quotation for an eligible request. |
| GET | `/api/v1/professional/quotations` | Professional | List quotations owned by the authenticated professional. |
| GET | `/api/v1/professional/quotations/{id}` | Professional | Retrieve one owned quotation. |
| GET | `/api/v1/professional/quotations/summary` | Professional | Return available-request and quotation counts for the professional dashboard. |
| GET | `/api/v1/customer/quotations` | Customer | Page through quotations for the authenticated customer's requests. |
| GET | `/api/v1/customer/quotations/{id}` | Customer | Retrieve a quotation only when its request belongs to the authenticated customer. |
| GET | `/api/v1/customer/quotations/summary` | Customer | Return the customer's request and received-quotation totals. |
| POST | `/api/v1/customer/quotations/{id}/accept` | Customer | Record acceptance of one eligible quotation for an owned request. |
| POST | `/api/v1/customer/quotations/{id}/reject` | Customer | Reject an eligible quotation; an inspected request is released for other professionals. |
| POST | `/api/v1/customer/quotations/{id}/decide-later` | Customer | Record a deferred decision and the inspection fee due. |
| POST | `/api/v1/customer/quotations/{id}/inspection-payment/mark-paid` | Customer | Record the customer's report that they paid the professional directly. |
| POST | `/api/v1/professional/quotations/{id}/inspection-payment/confirm` | Professional | Confirm receipt of a directly paid inspection fee for an owned quotation. |
| PUT | `/api/v1/professional/services/{id}/inspection-fee` | Professional | Set a non-negative, two-decimal inspection fee on an owned service association. |

Customer quotation lists are ordered by request and paged; a request's quotations may span pages.
Customer quotation responses include the request's inspection preference and the professional's
current experience for that service when the professional-service association exists.
The quotation model does not currently store estimated duration. GET operations are read-only and
do not modify quotations; customer decision and inspection-payment operations are described below.
New quotations expire seven days after submission, independently of request expiry; existing
persisted quotation expiry timestamps are not changed. Professionals cannot submit new
quotations after the request expiry timestamp.
For a `NeedsInspection` request, quotation submission requires `inspectionIsPaid` as a boolean.
A paid inspection requires a configured fee; free inspections snapshot zero. Direct requests cannot
include a paid inspection. The chosen option and fee are recorded on the original quotation and
returned as `inspectionIsPaid` and `inspectionFeeSnapshot`; older quotations retain null values.
Changing a professional's service fee does not change existing quotations.

Customer decision endpoints require the authenticated customer to own the request. Acceptance
requires an open request and a submitted, unexpired quotation; SQL Server locking and a filtered
unique index permit at most one accepted quotation per request. Acceptance records the agreed
original amount and any eligible inspection credit; it does not create a BookingConnection.
Rejection records the decision and, for an inspected quotation with a positive fee, releases the
assignment and records the fee as due. Decide Later is available for a completed inspection with
a positive fee and leaves the quotation submitted while recording the fee as due.

Inspection fees are paid directly to the professional, outside ServiceHub. The customer mark-paid
operation records `AwaitingConfirmation`, not `Paid`; only the professional who owns the quotation
can confirm receipt. Acceptance remains blocked until that confirmation after Decide Later. A
confirmed fee earns a 50% credit when the customer accepts before quotation expiry and within seven
days of confirmation; the credit is capped at the original quotation amount. No payment is collected
or transferred by the application.

Except for an active assigned inspection professional, professional request and quotation
responses include city, state, PIN, optional customer-entered general locality, and selected
coordinates, but not address line, landmark or contact information.
Customers retain access to their own complete location. The optional locality is supplied separately
when creating a request; it is null for existing requests. Exact coordinates may identify a residence.
Descriptions and locality are customer-provided text and should not contain private contact or address details.

For `NeedsInspection` requests, eligible professionals see an available assignment until one
professional claims it. The claim is serialized and guarded by a filtered unique index. Other
professionals no longer see that request in discovery and cannot read its details. The assigned
professional's list and dashboard count still include it (without the address). Only its assigned
professional receives the full address and landmark; no customer phone or other contact fields are
returned. The assigned professional records an `InspectionRecord` before submitting a repair
quotation. A `Rejected` quotation releases the assignment for discovery; the customer rejection
operation itself is not part of this change. `KnownProblem` direct requests retain multi-professional
quotation submission without an assignment.

The request detail and quotation responses include customer display name and customer profile ID.
The customer quotation response includes the professional profile ID. These identifiers are
not authorization credentials; ownership is always derived from the authenticated Identity user.

The professional identity is derived from the authenticated `oid`/object-identifier claim. The API
does not accept a ProfessionalProfileId for ownership. A professional cannot view their own
customer request, cannot quote an unrelated service, and cannot submit a second original quotation
for the same request. Original quotation amounts and descriptions are immutable after submission.

## 13.2 Reject Quotation

`POST /api/v1/quotations/{id}/reject`

Customer rejects one quotation.

Other valid quotations for the same request remain available.

## 13.3 Accept Quotation

`POST /api/v1/quotations/{id}/accept`

This operation initiates the booking connection workflow.

It must verify:

- The customer owns the ServiceRequest.
- The quotation belongs to that request.
- The quotation is still valid.
- No other active BookingConnection exists for the request.
- The quotation is eligible for selection.

The operation must be transaction-safe to prevent two simultaneous acceptances from creating two active booking connections.

---

# 14. Inspection APIs

Base path:

`/api/v1/inspections`

| Method | Endpoint                   | Description                      | Access                  |
| ------ | -------------------------- | -------------------------------- | ----------------------- |
| POST   | `/`                        | Record inspection outcome        | Professional            |
| GET    | `/{id}`                    | Retrieve inspection details      | Authorized participants |
| GET    | `/quotation/{quotationId}` | Retrieve inspection by quotation | Authorized participants |
| POST   | `/{id}/decision`           | Record customer decision         | Customer                |

## 14.1 Record Inspection

`POST /api/v1/inspections`

Request:

```json
{
  "quotationId": 801,
  "inspectionFee": 500.00,
  "inspectionDescription": "Pipe damaged near the kitchen sink"
}
```

The inspection record is associated with the quotation.

Only one inspection record per quotation is permitted under the proposed database design.

## 14.2 Customer Inspection Decision

`POST /api/v1/inspections/{id}/decision`

Immediate acceptance:

```json
{
  "decision": "AcceptImmediately"
}
```

Decide Later:

```json
{
  "decision": "DecideLater"
}
```

Rejection:

```json
{
  "decision": "Reject"
}
```

Business rules:

**Accept Immediately**

- Customer pays the quotation amount.
- No separate inspection fee is collected.

**Decide Later**

- Customer pays the inspection fee.
- The professional leaves.
- If the customer accepts within seven days, 50% of the inspection fee already paid is credited against the quotation amount.

**Reject**

- Customer pays the inspection fee.
- The process ends.

The backend must calculate the credit rather than trusting a frontend-supplied amount.

---

# 15. Negotiation APIs

Base path:

`/api/v1/negotiations`

| Method | Endpoint                           | Description                  | Access                  |
| ------ | ---------------------------------- | ---------------------------- | ----------------------- |
| POST   | `/offers`                          | Submit negotiation offer     | Booking participants    |
| GET    | `/quotations/{quotationId}/offers` | Retrieve negotiation history | Authorized participants |
| POST   | `/offers/{id}/accept`              | Accept an offer              | Authorized recipient    |
| POST   | `/offers/{id}/reject`              | Reject an offer              | Authorized recipient    |

## 15.1 Submit Offer

`POST /api/v1/negotiations/offers`

Request:

```json
{
  "quotationId": 801,
  "offeredAmount": 2200.00,
  "message": "Can you complete the repair for this amount?"
}
```

Business rules:

- Negotiation is allowed until mutual agreement.
- Original quotation remains unchanged.
- All offers must be preserved.
- Only authorized participants can negotiate.
- Final agreed amount must be stored separately.
- Negotiation ends once mutual agreement is reached.

---

# 16. Booking APIs

Base path:

`/api/v1/bookings`

| Method | Endpoint               | Description                                          | Access                 |
| ------ | ---------------------- | ---------------------------------------------------- | ---------------------- |
| POST   | `/`                    | Create booking connection through accepted quotation | Customer               |
| GET    | `/my-bookings`         | Retrieve own bookings                                | Customer/Professional  |
| GET    | `/{id}`                | Retrieve booking details                             | Booking participants   |
| GET    | `/request/{requestId}` | Retrieve booking history for request                 | Customer               |
| POST   | `/{id}/cancel`         | Cancel where permitted                               | Authorized participant |
| GET    | `/admin`               | Retrieve all bookings                                | Admin                  |

## 16.1 Create Booking Connection

The booking creation operation must be coordinated with quotation acceptance.

It must:

1. Validate quotation ownership and eligibility.
2. Validate request ownership.
3. Check for an existing active booking.
4. Create a BookingConnection.
5. Update the relevant quotation workflow status.
6. Preserve other valid quotations.
7. Record the action in the audit history where applicable.

The exact endpoint arrangement may be implemented as a single transactional acceptance operation instead of separate acceptance and booking-creation calls.

## 16.2 Booking Cancellation

Cancellation rules:

- Before appointment confirmation, cancellation is allowed only according to the approved booking workflow.
- If the booking connection is cancelled, its associated quotation becomes Cancelled, not Rejected.
- Other valid quotations remain available.
- Once the appointment is confirmed, the customer cannot cancel in the MVP.

The cancellation API must validate the current workflow state and actor permissions.

---

# 17. Appointment APIs

Base path:

`/api/v1/appointments`

| Method | Endpoint                         | Description                  | Access                       |
| ------ | -------------------------------- | ---------------------------- | ---------------------------- |
| POST   | `/booking/{bookingId}/proposals` | Propose appointment slots    | Professional                 |
| GET    | `/booking/{bookingId}/proposals` | Retrieve proposed slots      | Booking participants         |
| POST   | `/proposals/{id}/select`         | Select a proposed slot       | Customer                     |
| GET    | `/{id}`                          | Retrieve appointment details | Booking participants         |
| POST   | `/{id}/confirm`                  | Confirm appointment          | Authorized workflow          |
| PATCH  | `/{id}/status`                   | Update appointment status    | Authorized participant/Admin |

Business rules:

- One BookingConnection has one Appointment.
- Professionals propose available slots.
- Customers select a proposed slot.
- Appointment status is independent of BookingConnection status.
- Rescheduling is not supported in the MVP.
- Customer cancellation after appointment confirmation is not allowed.

Appointment status values are proposed as:

- Scheduled
- Confirmed
- InProgress
- Completed
- Cancelled
- NoShow

The exact transition and permission matrix must be approved before implementation.

---

# 18. Chat APIs

Base path:

`/api/v1/chat`

| Method | Endpoint                        | Description           | Access               |
| ------ | ------------------------------- | --------------------- | -------------------- |
| GET    | `/booking/{bookingId}/messages` | Retrieve chat history | Booking participants |
| POST   | `/booking/{bookingId}/messages` | Send a message        | Booking participants |

SignalR hub:

```text
/hubs/chat
```

Proposed SignalR operations:

| Operation        | Purpose                      |
| ---------------- | ---------------------------- |
| JoinBookingChat  | Join authorized booking chat |
| SendMessage      | Send real-time message       |
| ReceiveMessage   | Receive message              |
| LeaveBookingChat | Leave booking chat           |

Example message:

```json
{
  "bookingConnectionId": 901,
  "messageContent": "I will arrive at the scheduled time."
}
```

Business rules:

- Chat is booking-specific.
- Only booking participants can access messages.
- Messages must be stored in SQL Server.
- SignalR connection authorization is mandatory.
- Chat becomes read-only after booking completion or cancellation.
- The backend must validate booking status before accepting new messages.

---

# 19. Payment APIs

Base path:

`/api/v1/payments`

| Method | Endpoint               | Description                    | Access                     |
| ------ | ---------------------- | ------------------------------ | -------------------------- |
| POST   | `/`                    | Record customer payment        | Authorized workflow        |
| GET    | `/my-payments`         | Retrieve own payment history   | Customer                   |
| GET    | `/{id}`                | Retrieve payment details       | Owner/Admin                |
| GET    | `/booking/{bookingId}` | Retrieve booking payments      | Booking participants/Admin |
| POST   | `/{id}/adjustments`    | Record full refund or reversal | Admin                      |

Business rules:

- Cash is supported in the MVP.
- No automatic payment gateway is required.
- Original payment records must remain preserved.
- Partial refunds are not supported.
- Refunds and reversals require manual administrative handling.
- Payment adjustments must be auditable.

The exact relationship between payment records and multiple payment obligations must follow the approved PaymentAllocation design.

---

# 20. Commission APIs

Base path:

`/api/v1/commissions`

| Method | Endpoint                  | Description                                 | Access       |
| ------ | ------------------------- | ------------------------------------------- | ------------ |
| GET    | `/my-commissions`         | Retrieve own commission obligations         | Professional |
| GET    | `/{id}`                   | Retrieve commission details                 | Admin        |
| GET    | `/admin/outstanding`      | Retrieve outstanding commissions            | Admin        |
| POST   | `/admin/settlements`      | Record cash settlement                      | Admin        |
| GET    | `/admin/settlements`      | Retrieve settlement history                 | Admin        |
| GET    | `/admin/settlements/{id}` | Retrieve settlement details and allocations | Admin        |

Commission rules:

- Commission rate is 10%.
- Commission is calculated on the final agreed service amount.
- Inspection fees are excluded.
- Partial settlements are not supported.
- One settlement may cover multiple outstanding commission obligations.
- Commission information must not be exposed to customers.
- Professional settlement is recorded by an administrator.

Example settlement request:

```json
{
  "professionalProfileId": 301,
  "settlements": [
    {
      "commissionRecordId": 1001,
      "amount": 250.00
    },
    {
      "commissionRecordId": 1002,
      "amount": 400.00
    }
  ],
  "receivedAmount": 650.00,
  "settlementDate": "2026-12-22"
}
```

The backend must verify that:

- Both obligations belong to the specified professional.
- Both are outstanding.
- Each obligation is settled in full.
- The allocation total equals the received amount.
- Neither obligation has already been settled.

---

# 21. Notification APIs

Base path:

`/api/v1/notifications`

| Method | Endpoint        | Description                        | Access        |
| ------ | --------------- | ---------------------------------- | ------------- |
| GET    | `/`             | Retrieve own notifications         | Authenticated |
| GET    | `/unread-count` | Retrieve unread notification count | Authenticated |
| PATCH  | `/{id}/read`    | Mark notification as read          | Owner         |
| PATCH  | `/read-all`     | Mark all notifications as read     | Owner         |

Notification events:

- New quotation received.
- Quotation accepted.
- Quotation rejected.
- Negotiation offer received.
- Booking connection created.
- Appointment confirmed.
- New chat message.
- Request expiry.
- Quotation expiry.
- Booking reminders.
- Booking action timeouts.

Users must only access their own notifications.

---

# 22. Review and Rating APIs

Base path:

`/api/v1/reviews`

| Method | Endpoint                         | Description                         | Access            |
| ------ | -------------------------------- | ----------------------------------- | ----------------- |
| POST   | `/`                              | Submit review                       | Eligible Customer |
| GET    | `/professional/{professionalId}` | Retrieve professional reviews       | Public            |
| GET    | `/my-reviews`                    | Retrieve submitted reviews          | Customer          |
| GET    | `/admin`                         | Retrieve reviews for administration | Admin             |

Example request:

```json
{
  "bookingConnectionId": 901,
  "rating": 5,
  "comment": "The professional completed the work successfully."
}
```

Business rules:

- Only eligible customers can submit reviews.
- A review must be associated with a completed booking.
- One review per applicable booking is allowed.
- Reviews are immutable.
- Customers cannot edit or delete submitted reviews through ordinary APIs.

---

# 23. Admin APIs

Base path:

`/api/v1/admin`

| Method | Endpoint                           | Description                       |
| ------ | ---------------------------------- | --------------------------------- |
| GET    | `/dashboard`                       | Retrieve administrative dashboard |
| GET    | `/users`                           | Retrieve users                    |
| GET    | `/professionals`                   | Retrieve professionals            |
| PATCH  | `/professionals/{id}/verification` | Update verification status        |
| PATCH  | `/users/{id}/status`               | Activate/deactivate user          |
| GET    | `/service-requests`                | Retrieve all requests             |
| GET    | `/bookings`                        | Retrieve all bookings             |
| GET    | `/payments`                        | Retrieve payment records          |
| GET    | `/commissions`                     | Retrieve commission records       |
| GET    | `/audit-logs`                      | Retrieve audit history            |

All endpoints in this section require Admin authorization.

Financial actions must be separately audited.

---

# 24. Audit Log APIs

Base path:

`/api/v1/audit-logs`

| Method | Endpoint                          | Description                   | Access |
| ------ | --------------------------------- | ----------------------------- | ------ |
| GET    | `/`                               | Retrieve audit logs           | Admin  |
| GET    | `/{id}`                           | Retrieve audit log details    | Admin  |
| GET    | `/entity/{entityName}/{entityId}` | Retrieve history for a record | Admin  |

Audit records must capture:

- User who performed the operation.
- Action performed.
- Affected entity.
- Affected record identifier.
- Previous values where applicable.
- New values where applicable.
- Timestamp.

Audit logs must not be editable through ordinary APIs.

---

# 25. Background Processing

Background operations will be handled internally through ASP.NET Core BackgroundService.

These operations do not require public endpoints.

| Operation               | Responsibility                               |
| ----------------------- | -------------------------------------------- |
| Request Expiry          | Close requests after the configured expiry   |
| Quotation Expiry        | Expire quotations after their validity       |
| Booking Reminder        | Process pending booking reminders            |
| Booking Timeout         | Process booking actions after their deadline |
| Notification Generation | Create notifications for scheduled events    |

Requirements:

- Database-backed processing.
- Restart-safe execution.
- Idempotent processing.
- Failure logging.
- Duplicate execution prevention.

---

# 26. Security Requirements

The API must implement the following security measures:

1. JWT authentication.
2. Role-based authorization.
3. Resource ownership validation.
4. Input validation.
5. SQL injection prevention through EF Core parameterization.
6. Secure password hashing.
7. Rate limiting for sensitive endpoints.
8. Protection against unauthorized access to booking details.
9. Protection against unauthorized chat access.
10. Secure handling of financial operations.
11. No sensitive information in error responses.
12. HTTPS in production.
13. Secure secret management.
14. Audit logging for important administrative and financial operations.

The backend must never rely solely on frontend validation for enforcing business rules.

---

# 27. API Module Dependency Order

The following dependency order is recommended:

| Order | Module                 | Dependency                      |
| ----- | ---------------------- | ------------------------------- |
| 1     | Authentication         | None                            |
| 2     | User Profiles          | Authentication                  |
| 3     | Service Categories     | Authentication                  |
| 4     | Professional Services  | Profiles, Categories            |
| 5     | Locations              | Authentication                  |
| 6     | Professional Discovery | Profiles, Services, Locations   |
| 7     | Service Requests       | Profiles, Categories, Locations |
| 8     | Quotations             | Requests, Professional Services |
| 9     | Inspection             | Quotations                      |
| 10    | Negotiation            | Quotations                      |
| 11    | Booking                | Quotations, Requests            |
| 12    | Appointments           | Booking                         |
| 13    | Chat                   | Booking                         |
| 14    | Payments               | Booking, Inspection             |
| 15    | Commissions            | Booking, Payments               |
| 16    | Notifications          | All relevant modules            |
| 17    | Reviews                | Booking                         |
| 18    | Admin                  | All administrative modules      |
| 19    | Background Processing  | Requests, Quotations, Booking   |

---

# 28. API Testing Strategy

Every API must be tested for:

- Successful operation.
- Invalid input.
- Missing required fields.
- Unauthorized access.
- Forbidden access.
- Missing resource.
- Duplicate operation.
- Invalid workflow transition.
- Concurrent requests where relevant.
- Database constraint violations.

Testing tools:

- Swagger UI.
- Postman.
- xUnit.
- ASP.NET Core integration testing.

Critical concurrency tests must include:

- Two customers or requests attempting to create conflicting active booking connections.
- Multiple simultaneous quotation submissions.
- Duplicate settlement allocation attempts.
- Duplicate payment adjustment attempts.

---

# 29. API Specification Approval Checklist

Before implementation begins, review:

- [ ] Authentication and JWT flow.
- [ ] Customer and Professional profile model.
- [ ] Service category endpoints.
- [ ] Professional service endpoints.
- [ ] Location endpoints.
- [ ] Professional discovery and filters.
- [ ] Service request lifecycle.
- [ ] Multiple quotation workflow.
- [ ] Quotation acceptance and rejection.
- [ ] Inspection and inspection fee workflow.
- [ ] Negotiation workflow.
- [ ] BookingConnection lifecycle.
- [ ] Appointment lifecycle.
- [ ] Chat and SignalR authorization.
- [ ] Payment and allocation model.
- [ ] Commission settlement workflow.
- [ ] Notifications.
- [ ] Reviews.
- [ ] Admin operations.
- [ ] Audit logs.
- [ ] Background processing.

---

# 30. Next Step

After reviewing and approving this API Specification:

1. Finalize the pending database decisions.
2. Finalize the ER Diagram.
3. Validate the API endpoints against the final database model.
4. Define detailed request and response DTOs.
5. Define endpoint-specific validation rules.
6. Prepare the API implementation task breakdown.
7. Begin Phase 1 – Project Foundation.

**Important:** This document defines the proposed API contract. Endpoint implementation must follow the approved SRS, business decisions, database design and architecture.
