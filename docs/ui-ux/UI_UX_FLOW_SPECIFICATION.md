# ServiceHub – UI/UX Flow Specification

**Document:** UI/UX Flow Specification  
**Version:** 1.0  
**Status:** Proposed – Pending Review and Approval  
**Project:** ServiceHub  
**Frontend:** React + TypeScript + Vite + Material UI  
**Backend:** ASP.NET Core Web API  

---

# 1. Purpose

This document defines the user interface and user experience requirements for ServiceHub.

It describes:

- Application navigation.
- Screens available to each user role.
- Customer workflows.
- Professional workflows.
- Admin workflows.
- Forms and their input fields.
- Dashboard components.
- User interactions.
- Loading, error, empty, and success states.
- Responsive behavior.

The objective is to establish a consistent frontend structure before implementation.

# 2. User Roles

ServiceHub supports three primary roles.

| Role | Primary responsibility |
|---|---|
| Customer | Create service requests, compare quotations, select professionals, communicate, pay, and review. |
| Professional | Manage services, discover requests, submit quotations, inspect issues, communicate, and complete services. |
| Admin | Manage users, categories, transactions, commissions, and platform operations. |

The UI must display role-appropriate navigation and actions.

# 3. Application Structure

## 3.1 Public pages

These pages are available without authentication.

| Page | Purpose |
|---|---|
| Landing Page | Introduce ServiceHub and its services. |
| Login | Authenticate users. |
| Registration | Register a new account. |
| Forgot Password | Initiate password recovery. |
| Reset Password | Set a new password. |
| About | Explain the platform. |
| Contact | Provide contact information. |
| Terms and Conditions | Display platform terms. |
| Privacy Policy | Display privacy information. |

## 3.2 Authenticated application layout

After login, users should see a role-specific dashboard.

Common layout components:

- Header/navigation bar.
- Sidebar or responsive navigation drawer.
- Main content area.
- Notification icon.
- Profile menu.
- Logout action.
- Responsive mobile navigation.

The session survives a page refresh in the same browser tab. The JWT and its expiry are kept in
`sessionStorage`, and the user and roles are reloaded from `GET /api/v1/auth/me` before any
protected page renders. A rejected or expired token is cleared and leads to Login. If the server
cannot be reached, the token is kept and the user can retry or log out. There is no refresh token.

## 3.3 Suggested visual direction

The interface should feel:

- Modern and professional.
- Clean and uncluttered.
- Easy to navigate.
- Consistent across customer and professional experiences.
- Responsive on desktop, tablet, and mobile.

Use Material UI components consistently.

Suggested design elements:

| Element | Recommendation |
|---|---|
| Typography | Clear hierarchy using consistent heading sizes. |
| Buttons | Consistent primary and secondary actions. |
| Cards | Use for service categories, requests, and quotations. |
| Tables | Use for admin records and financial information. |
| Dialogs | Use for confirmation and important decisions. |
| Snackbars | Use for operation success and non-blocking errors. |
| Status chips | Use for request, quotation, and booking statuses. |
| Forms | Use clear labels, validation messages, and helpful placeholders. |

Colors, logo, typography, and branding remain subject to final design approval.

# 4. Customer Application

## 4.1 Customer navigation

Suggested sidebar:

1. Dashboard
2. Browse Services
3. My Requests
4. Quotations
5. Bookings
6. Messages
7. Notifications
8. Saved Locations
9. My Profile
10. Logout

The navigation should be responsive and should not display unauthorized professional or admin functionality.

## 4.2 Customer Dashboard

**Purpose:** Give customers a quick overview of their service activity.

Suggested components:

### Summary cards

- Total Requests
- Open Requests
- Quotations Received
- Active Bookings
- Completed Services

### Recent activity

Display:

- Recently created requests.
- Newly received quotations.
- Booking updates.
- Recent notifications.

### Quick actions

- Create Service Request.
- Browse Services.
- View Quotations.
- View Active Bookings.

### Empty state

If the customer has not created a request:

Display a friendly message and a Create Your First Request button.

## 4.3 Browse Services Page

**Purpose:** Allow customers to explore available service categories.

Display service cards containing:

- Service icon or image.
- Category name.
- Short description.
- Number of available professionals, if available.
- Select Service button.

Example categories:

- Plumbing.
- Electrical.
- Painting.
- Cleaning.
- Appliance Repair.
- Carpentry.
- Makeup.
- Catering.

Selecting a category takes the customer to the request creation flow.

## 4.4 Create Service Request

This is one of the most important customer screens.

Use a step-based form to avoid overwhelming the customer.

### Step 1: Select Service

Fields:

- Service category.
- Optional subcategory, if supported.
- Problem description.

### Step 2: Describe the Issue

Fields:

- Request title.
- Issue description.
- Optional image attachments.
- Additional notes.

### Step 3: Choose Request Type

Present two clear choices.

**Option A – I Know the Issue**

The customer knows what needs to be fixed and wants professionals to submit quotations.

**Option B – I Need an Inspection**

The customer is unsure about the exact issue and wants a professional to inspect it.

### Step 4: Select Service Location

Fields:

- Saved address selection.
- Add new address.
- Address label.
- House/building details.
- Street/locality.
- City.
- State.
- Postal code.
- Map location selection.
- Latitude and longitude stored from the selected location.

The application must use the selected service location, not continuous GPS tracking.

### Step 5: Review and Submit

Display:

- Selected service.
- Problem description.
- Request type.
- Service location.

Actions:

- Back.
- Edit.
- Submit Request.

After successful submission:

- Display confirmation.
- Show the request reference.
- Provide a View Request button.

## 4.5 My Requests Page

Display all customer requests.

Suggested filters:

- All.
- Open.
- In Progress.
- Closed.
- Completed.

Each request card should show:

- Request ID.
- Service category.
- Request description.
- Created date.
- Current status.
- Number of quotations received.
- Service location.

Actions depend on the request's business state.

Clicking a request opens the Request Details page.

**Important:** Final status labels must match the approved Entity Status & Transition Matrix.

## 4.6 Request Details Page

Display:

- Request information.
- Service location.
- Request type.
- Request timeline.
- Received quotations.
- Related booking information, if any.

The customer must be able to see multiple professional quotations for the same request.

This is a central ServiceHub experience.

## 4.7 Quotations Page

**Implemented Phase 4/5 view:** Received Quotations groups the authenticated customer's quotations
by request within each page and links to read-only quotation details. A request can continue on
another page. The dashboard shows request and quotation counts. The customer page shows professional
name and profile ID, amount, status badge, inspection requirement and fee as distinct from payment
state, current service experience when available, and submission/expiry dates. It does not navigate
back to the customer's own request location. Estimated service duration is not stored.

Professionals see locality, city, state, PIN and coordinates, but not the saved address line,
landmark or phone number during ordinary discovery and quotation. Exact coordinates may identify a
residence; customers are warned that coordinates can reveal a precise address and locality is shared.
Inspection-required requests are claimed by one eligible professional at a time. The assigned
professional alone can view the full address and mark the inspection completed; other professionals
see neither the assigned request nor its address. Professional request and quotation views identify
the customer by display name and profile ID without exposing contact information.

Professionals can configure a fee for each offered service and select a free inspection or an
inspection fee when quoting an inspection-required request. Customer and professional quotation
views show the saved fee choice when known. They do not present the fee as evidence of payment.
Inspection completion is recorded separately from quotation submission. Customer accept, reject,
Decide Later and payment workflows remain unimplemented.

Display quotations received from different professionals.

Each quotation card should include:

- Professional name.
- Profile image.
- Experience.
- Rating.
- Quoted amount.
- Quotation description.
- Submitted date.
- Validity date.
- Inspection details, where applicable.

Filters:

- Price.
- Experience.
- Rating.
- Distance.

Sorting:

- Nearest first by default.
- Price.
- Rating.
- Experience.

Actions:

- View Details.
- Reject Quotation.
- Negotiate.
- Accept Quotation.

The interface must make it clear that customers proceed with one professional at a time.

Rejecting one quotation must not remove other eligible quotations.

## 4.8 Quotation Details Page

Display:

- Professional information.
- Original quotation amount.
- Work description.
- Quotation validity.
- Inspection details.
- Negotiation history.
- Final agreed amount, when available.

The original quotation must never be visually presented as if it has been edited through negotiation.

Show the original quotation and final negotiated amount separately.

## 4.9 Inspection Decision Screen

When inspection is completed, display the professional's quotation and three relevant outcomes.

### Accept Now

Display the repair amount.

The customer pays the quotation amount only. No separate inspection fee applies.

### Decide Later

Display the inspection fee and explain that it must be paid before leaving the decision open.

Display the seven-day acceptance window and applicable inspection-credit explanation.

### Reject

Display the inspection fee payable and explain that the process ends after rejection.

The exact screen behavior must follow the confirmed inspection business rules.

## 4.10 Negotiation Screen

Provide a negotiation interface between the customer and professional.

Components:

- Original quotation.
- Current offer.
- Negotiation history.
- Offer amount input.
- Submit Offer button.
- Accept Offer button, where appropriate.

Every offer must be recorded separately.

The final mutually agreed amount must be displayed distinctly from the original quotation.

## 4.11 Bookings Page

Display:

- Active bookings.
- Upcoming appointments.
- Completed bookings.
- Cancelled bookings.

Each booking card should show:

- Booking reference.
- Professional information.
- Service request reference.
- Final agreed amount.
- Appointment status.
- Appointment date and time.

Actions depend on the booking's current status.

A customer must not see a cancellation action for a confirmed appointment in MVP.

## 4.12 Appointment Details Page

Display:

- Professional details.
- Booking details.
- Proposed appointment slots.
- Selected appointment.
- Appointment date and time.
- Current appointment status.

When the professional proposes slots, the customer should be able to select an available option.

The exact one-hour reminder and three-hour timeout behavior must follow the finalized scheduling workflow.

## 4.13 Messages Page

Display conversations associated with booking connections.

Conversation screen:

- Professional/customer identity.
- Message history.
- Message input.
- Send button.
- Message timestamps.

After booking completion or cancellation:

- Allow viewing previous messages.
- Disable message input.
- Display a read-only indicator.

Real-time messaging will use SignalR.

## 4.14 Notifications Page

Display:

- New quotations.
- Negotiation updates.
- Booking updates.
- Appointment reminders.
- Payment updates.
- Service completion updates.

Each notification should link to its relevant screen where possible.

## 4.15 Saved Locations Page

Allow customers to:

- View saved locations.
- Add a location.
- Edit a location.
- Delete a location, subject to reference and ownership rules.
- Select a default location, if this feature is approved.

## 4.16 Customer Profile Page

Display and allow editing of permitted profile fields.

Suggested fields:

- Full name.
- Email.
- Phone number.
- Profile image.
- Saved addresses.

Sensitive account information must be protected.

# 5. Professional Application

## 5.1 Professional navigation

Suggested sidebar:

1. Dashboard
2. My Services
3. Available Requests
4. My Quotations
5. Inspections
6. Bookings
7. Messages
8. Notifications
9. Earnings and Commission
10. My Profile
11. Logout

## 5.2 Professional Dashboard

Summary cards:

- Active Requests.
- Submitted Quotations.
- Pending Decisions.
- Active Bookings.
- Completed Services.
- Outstanding Commission, if visibility is approved.

Recent activity:

- New relevant service requests.
- Customer responses.
- Booking updates.
- Upcoming appointments.

## 5.3 Professional Profile Setup

Fields:

- Full name.
- Phone number.
- Profile image.
- Experience.
- Description.
- Service areas.
- Relevant documents, if verification is introduced.

Professional verification requirements remain pending.

## 5.4 My Services Page

Allow professionals to:

- View available service categories.
- Add services they provide.
- Update service descriptions.
- Manage service availability.

Do not introduce mandatory fixed service pricing because ServiceHub's MVP uses quotation-based pricing.

## 5.5 Available Requests Page

Display requests relevant to the professional's services.

Each request card should show:

- Request ID.
- Service category.
- Customer's problem description.
- Selected location.
- Approximate distance.
- Request type.
- Request creation date.
- Request status.

Filters:

- Service category.
- Location/distance.
- Request type.

Actions:

- View Request.
- Submit Quotation.

Professionals must not access requests they are not authorized to view.

## 5.6 Request Details Page

Display:

- Customer's service request.
- Problem description.
- Selected service location.
- Uploaded attachments, if permitted.
- Request type.
- Existing request status.

Action:

- Submit Quotation.

The interface must not expose customer contact details before the approved disclosure point.

## 5.7 Submit Quotation Page

Fields:

- Quoted amount.
- Work description.
- Estimated duration, if supported.
- Additional notes.
- Inspection-related details, if applicable.

Actions:

- Review.
- Submit Quotation.

After submission:

- Show success confirmation.
- Display quotation reference.
- Prevent direct editing of the original submitted quotation.

## 5.8 My Quotations Page

Display:

- Submitted quotations.
- Pending customer decisions.
- Negotiation activity.
- Accepted quotations.
- Rejected quotations.
- Cancelled quotations.
- Expired quotations.

Filters should follow the finalized quotation statuses.

## 5.9 Inspection Management Page

Display inspections associated with the professional.

Each inspection record should show:

- Request reference.
- Customer.
- Inspection details.
- Quotation information.
- Inspection fee.
- Decision status.

Actions:

- Record inspection outcome.
- Submit quotation, where appropriate.
- View customer decision.

The application must enforce the approved inspection payment and credit rules.

## 5.10 Negotiation Page

Provide the same negotiation history visible to the customer, with professional-specific actions.

The professional can:

- View customer offers.
- Submit a counteroffer.
- Accept a customer offer.

Original quotation information must remain unchanged.

## 5.11 Bookings Page

Display:

- Pending booking connections.
- Upcoming appointments.
- Active services.
- Completed services.
- Cancelled bookings.

Actions must follow approved booking and appointment rules.

## 5.12 Appointment Management Page

Allow the professional to:

- Propose appointment slots.
- View customer-selected slots.
- View confirmed appointments.
- Track appointment status.

Rescheduling is not part of MVP.

## 5.13 Professional Messages Page

Display booking-related conversations.

Features:

- Real-time messages.
- Message history.
- Booking reference.
- Customer identity.
- Read-only state after booking completion or cancellation.

## 5.14 Earnings and Commission Page

The commission details are admin-only unless additional professional visibility is approved.

Therefore, the professional dashboard should not expose commission calculations or platform financial reports without approval.

A basic service-history or payment-history screen may be considered separately.

# 6. Admin Application

## 6.1 Admin navigation

Suggested sidebar:

1. Dashboard
2. Users
3. Customers
4. Professionals
5. Service Categories
6. Service Requests
7. Quotations
8. Bookings
9. Payments
10. Commission Management
11. Settlements
12. Reviews
13. Audit Logs
14. Reports
15. Logout

## 6.2 Admin Dashboard

Summary cards:

- Total Customers.
- Total Professionals.
- Active Professionals.
- Total Service Requests.
- Active Bookings.
- Completed Services.
- Total Payments Recorded.
- Outstanding Commission.

Display charts and operational summaries where data is available.

## 6.3 User Management

Admin can:

- View users.
- Search users.
- Filter by role.
- View profile details.
- Suspend or deactivate users if the relevant business decision is approved.

Every important administrative action must be recorded in AuditLogs.

## 6.4 Professional Management

Display:

- Professional profile.
- Services offered.
- Experience.
- Ratings.
- Verification status, if applicable.
- Account status.

Verification actions depend on the finalized professional verification policy.

## 6.5 Service Category Management

Admin can:

- Create categories.
- Update category information.
- Activate/deactivate categories.
- Manage category descriptions and icons.

Category changes must not corrupt existing requests or quotation history.

## 6.6 Request and Booking Monitoring

Admin can view:

- Service requests.
- Related quotations.
- Booking connections.
- Appointment records.
- Current statuses.

Administrative correction permissions must be explicitly controlled and audited.

## 6.7 Payment Management

Display:

- Payment reference.
- Related transaction.
- Amount.
- Payment method.
- Payment status.
- Recorded date.
- Related adjustments.

The original financial record must remain preserved.

## 6.8 Commission Management

This is an admin-only module.

Display:

- Professional.
- Booking reference.
- Commission rate.
- Commission amount.
- Outstanding amount.
- Settled amount.
- Settlement status.

Admin actions:

- View commission records.
- Record cash settlements.
- Allocate settlements to commission obligations.
- View settlement history.

Every financial operation must be audited.

## 6.9 Review Management

Admin can view reviews and ratings.

Reviews must remain immutable.

Any exceptional administrative action must follow an approved moderation policy.

## 6.10 Audit Logs

Display:

- Actor.
- Action.
- Entity type.
- Entity reference.
- Timestamp.
- Relevant audit details.

Audit records must not be silently edited or deleted through ordinary admin screens.

# 7. Important End-to-End UI Journeys

## Journey 1: Customer creates a known-issue request

1. Customer logs in.
2. Opens Browse Services.
3. Selects a service category.
4. Enters the issue description.
5. Selects I Know the Issue.
6. Selects service location.
7. Reviews request details.
8. Submits request.
9. Sees request confirmation.
10. Tracks incoming quotations.

## Journey 2: Multiple professionals submit quotations

1. Professional A discovers the request.
2. Professional A submits a quotation.
3. Professional B discovers the same request.
4. Professional B submits a quotation.
5. Customer receives notifications.
6. Customer views both quotations.
7. Customer compares professional profiles and quoted amounts.

Multiple professionals must be able to respond to the same request.

## Journey 3: Customer rejects one quotation

1. Customer opens the quotation.
2. Reviews the professional's offer.
3. Rejects the quotation.
4. The rejected quotation is updated.
5. Other eligible quotations remain available.
6. Customer continues comparing options.

## Journey 4: Customer accepts a professional

1. Customer opens an eligible quotation.
2. Selects Accept.
3. Backend validates the request and quotation.
4. Backend creates the BookingConnection.
5. The system ensures no other active BookingConnection exists for the request.
6. The relevant booking workflow begins.
7. Other quotations remain governed by the approved quotation lifecycle.

## Journey 5: Inspection and immediate acceptance

1. Customer creates an inspection-needed request.
2. Professional responds.
3. Booking workflow is initiated.
4. Professional performs inspection.
5. Professional submits quotation.
6. Customer selects Accept Now.
7. Customer pays the quotation amount only.
8. Appointment workflow proceeds.

## Journey 6: Inspection and Decide Later

1. Customer receives the inspection result and quotation.
2. Customer selects Decide Later.
3. Customer pays the inspection fee.
4. Professional leaves.
5. Customer has seven days to decide.
6. If accepted within seven days, the approved 50% inspection-fee credit is applied.
7. If rejected, the inspection fee remains payable and the process ends.

## Journey 7: Negotiation

1. Customer opens quotation details.
2. Customer submits an offer.
3. Professional receives notification.
4. Professional accepts or submits a counteroffer.
5. Negotiation history is preserved.
6. Both parties reach mutual agreement.
7. Final agreed amount is recorded separately.
8. Booking workflow proceeds.

## Journey 8: Appointment scheduling

1. Professional proposes appointment slots.
2. Customer receives notification.
3. Customer selects an available slot.
4. Backend validates the selection.
5. Appointment is confirmed according to the approved scheduling workflow.
6. Both parties can view the appointment details.

## Journey 9: Service completion and payment

1. Professional performs the service.
2. Service completion is recorded by the authorized party.
3. Customer pays in cash.
4. Payment is recorded.
5. Commission is generated according to the approved rule.
6. Professional settles commission with ServiceHub in cash.
7. Customer can submit a review when eligible.

The exact completion and payment actors remain pending.

# 8. Common UI States

Every major screen must handle the following states.

| State | Expected UI behavior |
|---|---|
| Loading | Display progress indicator or skeleton. |
| Empty | Explain that no records are available and show an appropriate next action. |
| Error | Display a clear error message and retry action where appropriate. |
| Success | Display confirmation after successful operations. |
| Unauthorized | Redirect or show an access-denied message. |
| Expired | Display the expired status and explain unavailable actions. |
| Read-only | Display information without editable controls. |
| Conflict | Explain why the requested action cannot be completed. |

# 9. Responsive Design

The application must support:

- Desktop.
- Tablet.
- Mobile.

Desktop:

- Sidebar navigation.
- Multi-column dashboards.
- Tables for administrative records.

Mobile:

- Collapsible navigation.
- Single-column layouts.
- Responsive cards.
- Touch-friendly buttons.
- Forms that fit smaller screens.

Do not hide important business information on mobile.

# 10. Frontend Component Structure

Suggested React structure:

```text
src/
├── app/
│   ├── App.tsx
│   ├── routes.tsx
│   └── providers/
│
├── components/
│   ├── common/
│   ├── layout/
│   ├── forms/
│   ├── cards/
│   ├── tables/
│   └── feedback/
│
├── features/
│   ├── auth/
│   ├── customer/
│   ├── professional/
│   ├── services/
│   ├── requests/
│   ├── quotations/
│   ├── inspections/
│   ├── negotiations/
│   ├── bookings/
│   ├── appointments/
│   ├── chat/
│   ├── notifications/
│   ├── payments/
│   ├── commissions/
│   ├── reviews/
│   └── admin/
│
├── services/
│   ├── api/
│   └── signalr/
│
├── hooks/
├── context/
├── types/
├── utils/
└── theme/
```

This is a proposed structure, not a requirement to implement every module immediately.

# 11. Frontend Development Principles

1. Reuse common components.
2. Keep business logic out of presentation components.
3. Use API services for backend communication.
4. Keep authentication state centralized.
5. Use role-based route protection.
6. Display only actions permitted by the backend.
7. Treat backend validation as authoritative.
8. Use consistent status labels and status colors.
9. Handle API loading and error states.
10. Avoid duplicating backend business rules in the frontend.

# 12. Pending UI/UX Decisions

| ID | Decision | Status |
|---|---|---|
| UI-001 | Final brand name presentation, logo, and colors | Pending |
| UI-002 | Landing page design | Pending |
| UI-003 | Exact dashboard layout | Pending |
| UI-004 | Mobile-first versus desktop-first design | Pending |
| UI-005 | Profile image and attachment upload limits | Pending |
| UI-006 | Exact customer information visible to professionals | Pending |
| UI-007 | Whether professionals see any commission summary | Pending |
| UI-008 | Professional verification screens and workflow | Pending |
| UI-009 | Review moderation workflow | Pending |
| UI-010 | Exact notification presentation and preferences | Pending |
| UI-011 | Final request and booking status labels | Pending |
| UI-012 | Exact chat activation point | Pending |

# 13. UI/UX Acceptance Criteria

The frontend design is ready for implementation when:

- Customer, Professional, and Admin navigation are defined.
- Public pages and authenticated pages are separated.
- Customer request creation is documented.
- Multiple quotations can be displayed for one request.
- Sequential professional selection is reflected in the UI.
- Inspection decisions are represented correctly.
- Negotiation history is visible.
- Booking and appointment workflows are documented.
- Chat becomes read-only after completion or cancellation.
- Admin-only commission information is protected.
- All important screens have loading, empty, error, and success states.
- Responsive behavior is defined.
- Pending business decisions are not represented as finalized features.

---

**Next documentation task:** Testing Strategy & Acceptance Criteria.

**Development status:** Documentation and design phase. Coding has not started.