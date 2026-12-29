ServiceHub – Detailed Development Roadmap 

## Phase 3 implementation status

Customer request creation, owner-scoped listing/details/cancellation, and durable seven-day
expiry are implemented. The service request keeps the existing `Service` reference and a
request-bound location snapshot. Reusable saved locations, Photon/map selection, attachments,
professional request discovery, quotations and booking behavior remain outside this phase.

## Phase 2 implementation status

Catalogue and professional-service management are in progress. The additive database
migration has been applied; the API and frontend require completion of isolated
SQL-backed business-flow and authenticated browser verification before Phase 2 can be
declared complete. Inspection-fee modeling remains unresolved and is not implemented.
The local sample catalogue now contains six categories and 48 services. Anonymous browsing,
category images and service filtering were checked against the SQL-backed API; authenticated
professional and Admin workflows remain to be verified.

Project: ServiceHub 

Document: Development Plan 

Status: Proposed – Pending Final Documentation Approval 

Development Approach: Incremental Development 

Architecture: Modular Monolith 

Backend: ASP.NET Core Web API 

Frontend: React + TypeScript 

Database: SQL Server 

ORM: Entity Framework Core 

 

1. Development Strategy 

ServiceHub will be developed incrementally, module by module. 

We will not attempt to build the entire application at once. 

Each development phase must include: 

Requirement understanding. 

Technical design. 

Database changes, if required. 

Backend implementation. 

API testing. 

Frontend implementation. 

Frontend-backend integration. 

Functional testing. 

Documentation updates. 

Phase completion review. 

A phase must be tested and reviewed before moving to the next dependent phase. 

1.1 Development Principles 

Follow the approved SRS and business decisions. 

Maintain separation between Domain, Application, Infrastructure, and API layers. 

Keep controllers thin. 

Implement business rules in the appropriate application/domain components. 

Use DTOs for API communication. 

Use asynchronous database operations. 

Apply proper validation and exception handling. 

Maintain auditability for important operations. 

Never expose internal financial information to customers or professionals. 

Do not introduce AI features into the MVP. 

Avoid unnecessary architectural complexity. 

 

2. Phase Overview 

Phase 

Name 

Primary Outcome 

0 

Documentation Finalization 

Approved development specifications 

1 

Project Foundation 

Backend and frontend project setup 

2 

Authentication and User Profiles 

Registration, login, roles and profiles 

3 

Service Category Management 

Service catalogue and professional services 

4 

Location Management 

Service locations and geocoding 

5 

Professional Discovery 

Search, filters and professional listings 

6 

Service Request Management 

Customer service request lifecycle 

7 

Quotation Management 

Multiple professional quotations 

8 

Inspection Workflow 

Inspection and inspection fee handling 

9 

Negotiation 

Customer-professional quotation negotiation 

10 

Booking Management 

Booking connections and appointment workflow 

11 

Chat System 

Real-time booking-specific communication 

12 

Payment Management 

Customer payment records 

13 

Commission Management 

Commission calculation and cash settlement 

14 

Notifications 

In-app notifications and email notifications 

15 

Reviews and Ratings 

Customer feedback 

16 

Admin Module 

Administrative management and audit logs 

17 

Background Processing 

Expiry, reminders and timeouts 

18 

Integration and Testing 

End-to-end validation 

19 

Deployment 

Production-ready MVP 

 

3. Detailed Development Phases 

Phase 0 – Documentation Finalization 

Objective 

Complete all documentation before starting implementation. 

Activities 

Finalize SRS. 

Finalize System Architecture. 

Finalize Database Design. 

Prepare complete ER Diagram. 

Finalize business decisions. 

Prepare API specification. 

Finalize development roadmap. 

Define application configuration and environment requirements. 

Deliverables 

Approved SRS. 

Approved Architecture Document. 

Approved Database Design. 

ER Diagram. 

API Specification. 

Development Plan. 

Completion Criteria 

No unresolved critical business or database decisions should remain. 

 

Phase 1 – Project Foundation 

Objective 

Create the initial backend and frontend project structures. 

Backend 

Create the solution: 

ServiceHub/ 
│ 
├── ServiceHub.sln 
│ 
├── src/ 
│   ├── ServiceHub.API/ 
│   ├── ServiceHub.Application/ 
│   ├── ServiceHub.Domain/ 
│   └── ServiceHub.Infrastructure/ 
│ 
├── tests/ 
│   ├── ServiceHub.UnitTests/ 
│   └── ServiceHub.IntegrationTests/ 
│ 
├── frontend/ 
│   └── servicehub-client/ 
│ 
└── docs/ 

Backend Activities 

Create ASP.NET Core Web API project. 

Create Application, Domain and Infrastructure class libraries. 

Configure project references. 

Configure dependency injection. 

Configure SQL Server connection. 

Configure Entity Framework Core. 

Configure Swagger/OpenAPI. 

Add centralized exception handling. 

Add logging. 

Add environment-based configuration. 

Frontend Activities 

Create React + TypeScript application using Vite. 

Configure Material UI. 

Configure React Router. 

Configure Axios or an equivalent HTTP client. 

Establish reusable layout components. 

Create separate customer, professional and admin layouts. 

Deliverables 

Running backend API. 

Running React application. 

Successful database connection. 

Swagger accessible. 

Basic frontend navigation. 

Completion Criteria 

The backend and frontend must run independently and communicate successfully through a test API. 

 

Phase 2 – Authentication and User Profiles 

Objective 

Allow users to register, log in and operate under their respective roles. 

Backend 

ASP.NET Core Identity integration. 

User registration. 

Login. 

Logout/token handling. 

Password hashing. 

JWT authentication. 

Role-based authorization. 

Customer profile management. 

Professional profile management. 

Profile update APIs. 

Frontend 

Registration page. 

Login page. 

Customer dashboard layout. 

Professional dashboard layout. 

Profile creation forms. 

Profile management pages. 

Protected routes. 

Important Business Rule 

One user account may have both Customer and Professional profiles. 

Deliverables 

Authentication APIs. 

Customer profile APIs. 

Professional profile APIs. 

Registration and login screens. 

Completion Criteria 

A user must be able to register, authenticate and access authorized functionality. 

 

Phase 3 – Service Category Management 

Objective 

Establish the service catalogue. 

Backend 

Create service categories. 

Retrieve service categories. 

Update categories. 

Activate/deactivate categories. 

Associate professionals with service categories. 

Frontend 

Service category listing. 

Category selection. 

Professional service selection. 

Admin category management. 

Deliverables 

A functional service category catalogue. 

 

Phase 4 – Location Management 

Objective 

Allow customers and professionals to manage their service locations. 

Backend 

Save service location. 

Update service location. 

Store latitude and longitude. 

Retrieve location details. 

Calculate straight-line distance. 

Integrate geocoding provider. 

Frontend 

Location search. 

Address selection. 

Map-based location selection. 

Saved service location display. 

Technology 

OpenStreetMap. 

Leaflet. 

Photon geocoding. 

Important Business Rule 

The customer selects the location where the service is required. 

The system stores the selected service location coordinates. Continuous GPS tracking is not part of the MVP. 

 

Phase 5 – Professional Discovery 

Objective 

Allow customers to discover professionals. 

Backend 

Retrieve professionals by service category. 

Filter by price. 

Filter by experience. 

Filter by rating. 

Filter by location. 

Sort by distance. 

Retrieve professional profiles. 

Frontend 

Professional listing page. 

Professional details page. 

Search and filter interface. 

Rating and experience display. 

Distance display. 

Important Business Rule 

Default sorting is nearest professionals first. 

No fixed service MRP will be imposed. 

 

Phase 6 – Service Request Management 

Objective 

Allow customers to create and manage service requests. 

Backend 

Create service request. 

Retrieve customer requests. 

Retrieve request details. 

Update permitted request details. 

Close request. 

Track request status. 

Store service location. 

Store request description and attachments, if supported by the approved SRS. 

Frontend 

Create service request page. 

Select service category. 

Enter issue description. 

Select service location. 

Upload supporting images, if supported. 

View request history. 

View request status. 

Important Business Rules 

Customers can create multiple independent requests. 

Duplicate request detection is not included in the MVP. 

A request can receive quotations from multiple professionals. 

A request without quotations expires after seven days. 

Request expiry must not incorrectly terminate an existing active booking connection. 

 

Phase 7 – Quotation Management 

Objective 

Allow multiple professionals to submit quotations for the same service request. 

Backend 

Retrieve eligible service requests. 

Submit quotation. 

Retrieve quotations for a request. 

Retrieve professional's submitted quotations. 

Retrieve quotation details. 

Track quotation status. 

Manage quotation expiry. 

Maintain quotation history. 

Frontend 

Professional: 

Available requests. 

Request details. 

Submit quotation form. 

Submitted quotation history. 

Customer: 

View received quotations. 

Compare professionals. 

View quotation details. 

Reject quotation. 

Proceed with a selected quotation. 

Important Business Rules 

Multiple professionals can submit quotations for the same request. 

A professional cannot submit multiple original quotations for the same request. 

Original submitted quotations are immutable. 

Quotations remain valid until the earlier of their seven-day expiry or completion. 

Rejecting one quotation does not reject other quotations. 

Only one active booking connection may exist for a request. 

## Phase 4 implementation status

The professional discovery and original-quotation workflow is implemented. It includes
owner-scoped discovery, immutable submitted offers, one original offer per professional/request,
multiple professionals per request, quotation expiry, and professional frontend dashboard/list/detail
pages. Customer acceptance, rejection, negotiation, booking, and revised offers remain deferred.

 

Phase 8 – Inspection Workflow 

Objective 

Support requests where customers do not know the exact issue or repair cost. 

Backend 

Create inspection record. 

Record inspection details. 

Record inspection fee. 

Record quotation following inspection. 

Calculate inspection fee credit. 

Maintain inspection history. 

Frontend 

Inspection details. 

Inspection outcome. 

Quotation display. 

Accept or Decide Later options. 

Important Business Rules 

Immediate Acceptance: 

Customer accepts the quotation immediately. 

Customer pays the quoted repair amount. 

No separate inspection fee is collected. 

Decide Later: 

Customer pays the inspection fee. 

Professional leaves. 

If accepted within seven days, customer pays the quotation amount minus 50% of the inspection fee already paid. 

Rejection: 

Customer pays the inspection fee. 

The process ends. 

Only one inspection record is permitted per quotation under the proposed database design. 

 

Phase 9 – Negotiation 

Objective 

Allow customers and professionals to negotiate quotation amounts. 

Backend 

Submit negotiation offer. 

Retrieve negotiation history. 

Accept an offer. 

Reject an offer. 

Track mutual agreement. 

Maintain original quotation separately from negotiated offers. 

Store final agreed amount. 

Frontend 

Negotiation interface. 

Offer submission. 

Offer history. 

Accept/reject controls. 

Final agreed amount display. 

Important Business Rules 

Negotiation is allowed until mutual agreement. 

Original quotation must not be overwritten. 

Every negotiation offer must be traceable. 

Final agreed amount must be stored separately. 

Negotiation ends when mutual agreement is reached. 

 

Phase 10 – Booking Management 

Objective 

Convert an accepted professional quotation into a booking connection and appointment. 

Backend 

Create BookingConnection. 

Retrieve booking details. 

Manage booking connection status. 

Propose appointment slots. 

Select appointment slot. 

Confirm appointment. 

Maintain booking history. 

Enforce one active booking connection per request. 

Frontend 

Booking details. 

Appointment slot proposals. 

Appointment confirmation. 

Booking status display. 

Booking history. 

Important Business Rules 

BookingConnection and Appointment are separate entities. 

One BookingConnection can have one Appointment. 

One ServiceRequest can have multiple historical BookingConnections. 

Only one active BookingConnection is allowed per ServiceRequest. 

Customer cannot cancel after appointment confirmation in the MVP. 

Rescheduling is not supported. 

 

Phase 11 – Chat System 

Objective 

Enable communication between the customer and selected professional. 

Backend 

SignalR integration. 

Create booking-specific chat connection. 

Send messages. 

Receive messages. 

Store messages in SQL Server. 

Retrieve chat history. 

Validate booking participants. 

Enforce read-only chat after booking completion or cancellation. 

Frontend 

Chat window. 

Message history. 

Real-time message updates. 

Message timestamps. 

Connection status. 

Important Business Rules 

Chat is associated with a BookingConnection. 

Only booking participants can access the chat. 

Messages must be persisted. 

Chat history becomes read-only after booking completion or cancellation. 

 

Phase 12 – Payment Management 

Objective 

Maintain customer payment records. 

Backend 

Record customer payment. 

Associate payment with the applicable booking or financial obligation. 

Record payment allocations. 

Retrieve payment history. 

Record full refunds and reversals. 

Maintain financial audit information. 

Frontend 

Payment summary. 

Payment history. 

Payment status. 

Payment details. 

Important Business Rules 

Cash payments are supported in the MVP. 

No automatic payment gateway collection is required. 

Original payment records must remain preserved. 

Partial refunds are not supported. 

Refunds and reversals require manual administrative handling. 

 

Phase 13 – Commission Management 

Objective 

Track ServiceHub's professional commission. 

Backend 

Generate commission record. 

Calculate commission. 

Retrieve outstanding commission obligations. 

Record cash settlement. 

Allocate settlement across commission obligations. 

Retrieve settlement history. 

Maintain audit records. 

Admin Frontend 

Commission dashboard. 

Professional-wise outstanding commission. 

Settlement records. 

Settlement allocation details. 

Important Business Rules 

Commission rate: 10%. 

Commission base: final agreed service amount. 

Inspection fees are excluded. 

Partial commission settlements are not supported. 

One settlement may cover multiple commission obligations. 

Commission details are visible only to administrators. 

Professionals settle commission with ServiceHub in cash. 

 

Phase 14 – Notifications 

Objective 

Inform users about important system events. 

Backend 

Notification creation. 

Notification retrieval. 

Mark notification as read. 

Notification history. 

Email notification integration. 

Frontend 

Notification icon. 

Notification list. 

Unread count. 

Notification details. 

Events 

New quotation received. 

Quotation accepted or rejected. 

Negotiation offer received. 

Booking connection created. 

Appointment confirmed. 

New chat message. 

Request expiry. 

Quotation expiry. 

Booking reminders and timeouts. 

 

Phase 15 – Reviews and Ratings 

Objective 

Allow customers to provide feedback after service completion. 

Backend 

Submit review. 

Retrieve reviews. 

Calculate professional rating. 

Validate review eligibility. 

Enforce review immutability. 

Frontend 

Submit review page. 

Professional rating display. 

Review history. 

Important Business Rules 

Reviews are immutable. 

Review eligibility must be associated with a completed booking. 

Duplicate reviews for the same applicable booking must be prevented. 

 

Phase 16 – Admin Module 

Objective 

Provide administrative control over ServiceHub. 

Backend 

User management. 

Professional management. 

Service category management. 

Request monitoring. 

Booking monitoring. 

Payment monitoring. 

Commission monitoring. 

Settlement management. 

Audit log retrieval. 

Frontend 

Admin dashboard. 

User management screens. 

Professional management screens. 

Service category management. 

Financial dashboard. 

Audit log viewer. 

Important Business Rules 

Commission information is restricted to administrators. 

Administrative financial operations must be auditable. 

Audit logs must record who performed an action, what action occurred and when. 

 

Phase 17 – Background Processing 

Objective 

Automate time-dependent workflow operations. 

Technology 

ASP.NET Core BackgroundService with database-backed polling. 

Tasks 

Service request expiry. 

Quotation expiry. 

Booking reminders. 

Booking action timeouts. 

Scheduled notification generation. 

Reliability Requirements 

Persist processing timestamps. 

Support application restart recovery. 

Prevent duplicate processing. 

Log failed operations. 

Maintain idempotency. 

 

Phase 18 – Integration and Testing 

Objective 

Validate the complete ServiceHub workflow. 

Testing Categories 

Unit Testing 

Business rules. 

Domain logic. 

Commission calculations. 

Inspection credit calculations. 

Status transitions. 

Integration Testing 

API and database integration. 

Authentication. 

Booking workflows. 

Financial records. 

SignalR authorization. 

Frontend Testing 

Forms. 

Navigation. 

Role-based access. 

API integration. 

Error handling. 

End-to-End Testing 

Test the complete customer journey: 

Customer registers. 

Customer creates a service request. 

Multiple professionals receive or discover the request. 

Professionals submit quotations. 

Customer compares quotations. 

Customer negotiates. 

Customer selects one professional. 

Booking connection is created. 

Appointment is proposed and confirmed. 

Customer and professional communicate through chat. 

Service is completed. 

Customer payment is recorded. 

Commission is generated. 

Professional settles commission. 

Customer submits a review. 

Also test rejection, expiry, inspection, Decide Later, booking cancellation before confirmation, and other exception scenarios. 

 

Phase 19 – Deployment 

Objective 

Deploy the tested MVP. 

Activities 

Configure production SQL Server. 

Configure backend hosting. 

Configure frontend hosting. 

Configure environment variables. 

Configure HTTPS. 

Configure database migrations. 

Configure logging. 

Configure backups. 

Configure deployment pipeline. 

Perform production smoke tests. 

Deliverables 

Deployed frontend. 

Deployed backend. 

Production database. 

Deployment documentation. 

Basic operational monitoring. 

 

4. Development Completion Criteria 

A phase is considered complete only when: 

Its approved requirements are implemented. 

Backend APIs are tested. 

Frontend functionality is integrated. 

Business rules are validated. 

Database constraints are verified. 

Authorization is tested. 

Errors are handled properly. 

Documentation is updated. 

No critical defects remain. 

5. Development Rules 

Do not implement multiple unrelated modules simultaneously without an agreed dependency plan. 

Do not skip database design before implementing a module. 

Do not directly expose database entities through APIs. 

Do not put business logic inside controllers. 

Do not bypass business rules through frontend-only validation. 

Do not hardcode secrets or connection strings. 

Do not delete historical financial or audit records. 

Do not introduce features outside the approved MVP scope without documenting them. 

Test each completed module before proceeding. 

Maintain Git commits at logical milestones. 

6. Immediate Next Actions 

Before Phase 1 begins: 

Review and approve the ten proposed database decisions. 

Consolidate the SRS addendum. 

Consolidate the System Architecture addendum. 

Finalize the Database Design. 

Prepare the complete ER Diagram. 

Prepare the API Specification. 

Review the detailed development roadmap. 

Approve the documentation baseline. 

Development should begin only after these steps are completed. 

 