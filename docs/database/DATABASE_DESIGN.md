ServiceHub – System Architecture Document 

## Phase 3 implemented service requests

The additive `Phase3ServiceRequests` migration creates `ServiceRequests`, referencing an existing
`CustomerProfile` and `Service` with restricted deletes. It stores the request description/type,
inspection indication, address/coordinate snapshot, Open/Closed/Cancelled status, expiry and
audit timestamps, nullable close/cancel timestamps and a SQL Server rowversion. Indexes support
owner/date paging and due-request processing. The request location is deliberately a snapshot,
not a reusable `ServiceLocation`; saved locations and Photon/map selection remain a later phase.
The expiry worker polls persisted timestamps every minute and atomically closes due Open rows.
No existing table or row is modified by this migration.

## Phase 2 implementation note

Migration `20261223055152_Phase2ServiceCatalogue` adds ServiceCategories, Services and
ProfessionalServices to the existing ServiceHub database. Services reference categories;
professional services reference both an existing ProfessionalProfile and a Service.
Unique indexes cover category names, category/service names and profile/service pairs.
Catalogue and association foreign keys restrict deletion to preserve relationships.
Experience is constrained to integer years from 0 to 100. No inspection-fee fields were added.

The optional `backend/ServiceHub.Infrastructure/Persistence/Seeds/Phase2Catalogue.sql` script
populates missing sample services in the six existing active categories. It preserves existing
services and associations and replaces only the approved category image values; it stops if a
category is missing, inactive or has an unexpected image. Run it against the intended database
with SQL Server integrated authentication, for example:

```powershell
sqlcmd -S localhost -d ServiceHub -E -C -b -i backend\ServiceHub.Infrastructure\Persistence\Seeds\Phase2Catalogue.sql
```

The script is transactional and safe to rerun when its preconditions still hold. It is not a
migration and does not create categories, schemas, prices or fees.

Project Name: ServiceHub 

Document: System Architecture Document 

Version: 1.0 

Status: Architecture Proposal 

Phase: System Architecture 

Frontend: React + TypeScript 

Backend: ASP.NET Core Web API (.NET) 

Database: Microsoft SQL Server 

 

1. Introduction 

1.1 Purpose 

This document describes the proposed system architecture for ServiceHub, a service marketplace platform that connects customers with professionals who provide services such as plumbing, electrical work, makeup, catering, and other service categories. 

The purpose of this document is to define: 

Overall system architecture. 

Frontend and backend technologies. 

Backend project structure. 

Application layers and their responsibilities. 

Database architecture. 

Communication between frontend and backend. 

Authentication and authorization. 

Real-time communication. 

Background processing. 

External integrations. 

Security considerations. 

Deployment architecture. 

Technical decisions and future considerations. 

This document will serve as the technical foundation for the implementation phase. 

1.2 Project Overview 

ServiceHub allows customers to create service requests and receive quotations from multiple registered professionals. 

Customers can compare quotations, communicate with professionals, negotiate prices, schedule appointments, and proceed with a selected professional. 

Professionals can register, manage their service offerings, receive relevant requests, submit quotations, communicate with customers, and manage appointments. 

Administrators manage the platform, monitor users, and maintain financial and operational records. 

1.3 Architecture Goals 

The architecture should: 

Be modular and maintainable. 

Support independent development of frontend and backend. 

Separate business logic from infrastructure concerns. 

Support multiple professionals responding to the same request. 

Preserve quotation, negotiation, booking, and payment history. 

Prevent inconsistent booking and financial records. 

Support real-time chat and notifications. 

Support scheduled background operations. 

Provide secure role-based and resource-based access. 

Allow future expansion without requiring a complete architectural redesign. 

 

2. Technology Stack 

The following technologies are proposed for the MVP. 

Layer 

Technology 

Purpose 

Frontend 

React 

User interface 

Frontend Language 

TypeScript 

Type safety 

UI Framework 

Material UI 

UI components 

Routing 

React Router 

Client-side navigation 

API Communication 

Axios 

HTTP communication 

Server State 

TanStack Query 

API data management 

Form Management 

React Hook Form 

Form handling 

Form Validation 

Zod 

Client-side validation 

Backend 

ASP.NET Core Web API 

Backend application 

Backend Language 

C# 

Business logic 

ORM 

Entity Framework Core 

Database access 

Database 

SQL Server 

Persistent data storage 

Authentication 

ASP.NET Core Identity + JWT 

Authentication and authorization 

Real-Time Communication 

SignalR 

Chat and real-time notifications 

Background Processing 

Hangfire (proposed) 

Scheduled and recurring jobs 

Maps 

Leaflet 

Map interface 

Map Data 

OpenStreetMap 

Map data 

Geocoding 

Photon 

Address search and geocoding 

Backend Testing 

xUnit 

Unit and integration testing 

API Documentation 

Swagger / OpenAPI 

API documentation 

Version Control 

Git + GitHub 

Source control 

Deployment 

Docker (proposed) 

Application packaging 

Technology choices marked as proposed should be finalized before implementation. 

 

3. Overall System Architecture 

3.1 Architectural Style 

ServiceHub will follow a Modular Monolith Architecture with Layered Architecture. 

A modular monolith means: 

The application runs as one backend deployment. 

Business functionality is separated into logical modules. 

Each module has clearly defined responsibilities. 

Modules communicate through application-level interfaces and controlled dependencies. 

The application does not require separate microservices for each business module. 

This approach is suitable for the MVP because it reduces deployment and operational complexity while maintaining modularity. 

3.2 High-Level Architecture Diagram 

                   SERVICEHUB USERS 
                           | 
          +----------------+----------------+ 
          |                |                | 
       Customer        Professional       Admin 
          |                |                | 
          +----------------+----------------+ 
                           | 
                           v 
                 REACT FRONTEND 
                  React + TypeScript 
                           | 
               +-----------+-----------+ 
               |                       | 
               v                       v 
          REST API                SignalR Hub 
               |                       | 
               +-----------+-----------+ 
                           | 
                           v 
                ASP.NET CORE WEB API 
                           | 
              +------------+------------+ 
              |                         | 
              v                         v 
       APPLICATION LAYER           DOMAIN LAYER 
              |                         | 
              +------------+------------+ 
                           | 
                           v 
                  INFRASTRUCTURE 
                           | 
        +------------------+------------------+ 
        |                  |                  | 
        v                  v                  v 
    SQL SERVER        EXTERNAL SERVICES   BACKGROUND JOBS 
        |                  |                  | 
        |             Geocoding, Email     Expiry, Reminders, 
        |             File Storage        Timeouts 
        | 
        v 
   PERSISTENT DATA 

3.3 Main Components 

The system consists of the following major components: 

React frontend. 

ASP.NET Core Web API. 

Application layer. 

Domain layer. 

Infrastructure layer. 

SQL Server database. 

SignalR real-time communication. 

Background job processing. 

External integrations. 

 

4. Backend Architecture 

4.1 Backend Architectural Pattern 

The backend will follow a four-layer architecture. 

The four layers are: 

API Layer 

Application Layer 

Domain Layer 

Infrastructure Layer 

Each layer has a specific responsibility. 

4.2 Backend Solution Structure 

The proposed solution structure is: 

ServiceHub/ 
│ 
├── ServiceHub.sln 
│ 
├── src/ 
│   │ 
│   ├── ServiceHub.API/ 
│   │ 
│   ├── ServiceHub.Application/ 
│   │ 
│   ├── ServiceHub.Domain/ 
│   │ 
│   └── ServiceHub.Infrastructure/ 
│ 
├── tests/ 
│   │ 
│   ├── ServiceHub.UnitTests/ 
│   │ 
│   ├── ServiceHub.IntegrationTests/ 
│   │ 
│   └── ServiceHub.ArchitectureTests/ 
│ 
├── docs/ 
│   │ 
│   ├── requirements/ 
│   ├── architecture/ 
│   ├── database/ 
│   ├── api/ 
│   ├── business-rules/ 
│   ├── testing/ 
│   └── deployment/ 
│ 
└── README.md 

4.3 API Layer – ServiceHub.API 

Responsibility 

The API layer acts as the entry point for frontend requests. 

It receives HTTP requests, validates incoming data, identifies the authenticated user, and forwards requests to the Application layer. 

Main Components 

Controllers 

SignalR Hubs 

Middleware 

Authentication configuration 

Authorization configuration 

Dependency injection configuration 

API filters 

Exception handling 

Swagger configuration 

Application startup configuration 

Example Controllers 

Controllers/ 
│ 
├── AuthController.cs 
├── CustomersController.cs 
├── ProfessionalsController.cs 
├── ServicesController.cs 
├── ServiceRequestsController.cs 
├── QuotationsController.cs 
├── NegotiationsController.cs 
├── InspectionsController.cs 
├── BookingsController.cs 
├── AppointmentsController.cs 
├── ChatController.cs 
├── NotificationsController.cs 
├── PaymentsController.cs 
├── CommissionsController.cs 
├── ReviewsController.cs 
└── AdminController.cs 

Important Design Principle 

Controllers should remain thin. 

They should not contain complex business logic or directly implement business workflows. 

Their responsibilities are: 

Receive requests. 

Validate request structure. 

Obtain authenticated user information. 

Call the appropriate application operation. 

Return appropriate HTTP responses. 

 

4.4 Application Layer – ServiceHub.Application 

Responsibility 

The Application layer coordinates business use cases. 

It connects the API layer with the Domain layer and Infrastructure implementations. 

It defines how individual business operations are executed. 

Responsibilities 

Application use cases. 

Request and response DTOs. 

Interfaces. 

Validation. 

Workflow orchestration. 

Authorization-related application checks. 

Transaction coordination. 

Application-level event handling. 

Proposed Feature Structure 

ServiceHub.Application/ 
│ 
├── Features/ 
│   │ 
│   ├── Authentication/ 
│   │ 
│   ├── Customers/ 
│   │ 
│   ├── Professionals/ 
│   │ 
│   ├── Services/ 
│   │ 
│   ├── ServiceRequests/ 
│   │   ├── CreateRequest/ 
│   │   ├── UpdateRequest/ 
│   │   ├── GetRequests/ 
│   │   └── CloseRequest/ 
│   │ 
│   ├── Quotations/ 
│   │   ├── SubmitQuotation/ 
│   │   ├── GetQuotations/ 
│   │   ├── AcceptQuotation/ 
│   │   ├── RejectQuotation/ 
│   │   └── DecideLater/ 
│   │ 
│   ├── Negotiations/ 
│   │   ├── SubmitOffer/ 
│   │   ├── AcceptOffer/ 
│   │   └── GetNegotiationHistory/ 
│   │ 
│   ├── Inspections/ 
│   │ 
│   ├── Bookings/ 
│   │   ├── CreateBooking/ 
│   │   ├── CancelBookingConnection/ 
│   │   └── GetBookingHistory/ 
│   │ 
│   ├── Appointments/ 
│   │   ├── ProposeSlots/ 
│   │   └── ConfirmAppointment/ 
│   │ 
│   ├── Chat/ 
│   │ 
│   ├── Notifications/ 
│   │ 
│   ├── Payments/ 
│   │ 
│   ├── Commissions/ 
│   │ 
│   ├── Reviews/ 
│   │ 
│   └── Admin/ 
│ 
├── Interfaces/ 
│ 
├── DTOs/ 
│ 
├── Validators/ 
│ 
├── Common/ 
│ 
└── DependencyInjection.cs 

Example Application Use Cases 

Feature 

Application Operation 

Customer 

Register customer 

Professional 

Register professional 

Service Request 

Create service request 

Quotation 

Submit quotation 

Quotation 

Accept quotation 

Quotation 

Reject quotation 

Negotiation 

Submit negotiation offer 

Booking 

Create booking connection 

Appointment 

Propose appointment slots 

Appointment 

Confirm appointment 

Chat 

Retrieve chat history 

Payment 

Record cash payment 

Commission 

Calculate commission 

Commission 

Record commission settlement 

Review 

Submit review 

Each use case should have a clear responsibility. 

 

4.5 Domain Layer – ServiceHub.Domain 

Responsibility 

The Domain layer contains the core business concepts and business rules of ServiceHub. 

It should not depend on: 

ASP.NET Core. 

Entity Framework Core. 

SQL Server. 

External APIs. 

Frontend technologies. 

The Domain layer should remain independent of infrastructure. 

Main Components 

Entities. 

Enums. 

Value Objects. 

Domain Events. 

Domain Exceptions. 

Business Invariants. 

Proposed Domain Entities 

ServiceHub.Domain/ 
│ 
├── Entities/ 
│   │ 
│   ├── User.cs 
│   ├── CustomerProfile.cs 
│   ├── ProfessionalProfile.cs 
│   ├── ServiceCategory.cs 
│   ├── ProfessionalService.cs 
│   ├── ServiceRequest.cs 
│   ├── Quotation.cs 
│   ├── NegotiationOffer.cs 
│   ├── InspectionRecord.cs 
│   ├── Booking.cs 
│   ├── Appointment.cs 
│   ├── ChatMessage.cs 
│   ├── Payment.cs 
│   ├── CommissionRecord.cs 
│   ├── CommissionPayment.cs 
│   ├── Review.cs 
│   ├── Notification.cs 
│   └── AuditLog.cs 
│ 
├── Enums/ 
│ 
├── ValueObjects/ 
│ 
├── Events/ 
│ 
├── Exceptions/ 
│ 
└── Common/ 

The final entity list and attributes will be established during database design. 

 

4.6 Infrastructure Layer – ServiceHub.Infrastructure 

Responsibility 

The Infrastructure layer implements technical operations and external integrations. 

It provides implementations for interfaces defined by the Application layer and other appropriate abstractions. 

Responsibilities 

Entity Framework Core. 

SQL Server connectivity. 

Database configurations. 

ASP.NET Core Identity integration. 

JWT-related infrastructure. 

Email service integration. 

File storage. 

Geocoding integration. 

Background job processing. 

External service integrations. 

Repository implementations, where needed. 

Proposed Structure 

ServiceHub.Infrastructure/ 
│ 
├── Persistence/ 
│   ├── ServiceHubDbContext.cs 
│   ├── Configurations/ 
│   ├── Migrations/ 
│   └── SeedData/ 
│ 
├── Identity/ 
│ 
├── Repositories/ 
│ 
├── Services/ 
│   ├── EmailService.cs 
│   ├── GeocodingService.cs 
│   └── FileStorageService.cs 
│ 
├── BackgroundJobs/ 
│ 
├── ExternalServices/ 
│ 
└── DependencyInjection.cs 

 

5. Dependency Flow 

The architecture should maintain the following dependency direction: 

            API 
              | 
              v 
         APPLICATION 
              | 
              v 
            DOMAIN 
 
       INFRASTRUCTURE 
              | 
              +---- Implements interfaces 
                    defined by inner layers 

Dependency Rules 

API depends on Application. 

Application depends on Domain. 

Infrastructure depends on Application and Domain where necessary to implement their abstractions. 

Domain does not depend on other application layers. 

Application should not directly depend on concrete database implementations. 

External integrations should be accessed through abstractions. 

This ensures that business rules remain independent of technical implementation details. 

 

6. Frontend Architecture 

6.1 Frontend Technology 

The frontend will use: 

React. 

TypeScript. 

Material UI. 

React Router. 

Axios. 

TanStack Query. 

React Hook Form. 

Zod. 

SignalR Client. 

Leaflet. 

6.2 Frontend Structure 

The frontend will follow a feature-based architecture. 

servicehub-client/ 
│ 
├── public/ 
│ 
├── src/ 
│   │ 
│   ├── app/ 
│   │   ├── App.tsx 
│   │   ├── routes.tsx 
│   │   └── providers/ 
│   │ 
│   ├── components/ 
│   │   ├── common/ 
│   │   ├── layout/ 
│   │   └── shared/ 
│   │ 
│   ├── features/ 
│   │   │ 
│   │   ├── auth/ 
│   │   ├── customer/ 
│   │   ├── professional/ 
│   │   ├── services/ 
│   │   ├── requests/ 
│   │   ├── quotations/ 
│   │   ├── negotiations/ 
│   │   ├── inspections/ 
│   │   ├── bookings/ 
│   │   ├── appointments/ 
│   │   ├── chat/ 
│   │   ├── notifications/ 
│   │   ├── payments/ 
│   │   ├── commissions/ 
│   │   ├── reviews/ 
│   │   └── admin/ 
│   │ 
│   ├── services/ 
│   │   ├── api/ 
│   │   └── signalr/ 
│   │ 
│   ├── hooks/ 
│   │ 
│   ├── context/ 
│   │ 
│   ├── types/ 
│   │ 
│   ├── utils/ 
│   │ 
│   ├── theme/ 
│   │ 
│   └── main.tsx 
│ 
├── package.json 
└── README.md 

6.3 Frontend Responsibilities 

The frontend will provide separate experiences for: 

Customer 

Registration and login. 

Profile management. 

Service discovery. 

Service request creation. 

Viewing quotations. 

Comparing professionals. 

Negotiation. 

Booking management. 

Appointment selection. 

Chat. 

Payment information. 

Reviews and ratings. 

Professional 

Registration and profile management. 

Service management. 

Receiving service requests. 

Submitting quotations. 

Managing inspections. 

Negotiating with customers. 

Managing booking connections. 

Proposing appointment slots. 

Chat. 

Viewing earnings and commission information. 

Admin 

Dashboard. 

Customer management. 

Professional management. 

Service category management. 

Booking monitoring. 

Payment monitoring. 

Commission tracking. 

Commission settlement records. 

Audit log access. 

 

7. Core Business Module Architecture 

The following modules represent the main functional areas of ServiceHub. 

7.1 Authentication and User Management 

Responsible for: 

Customer registration. 

Professional registration. 

Login and logout. 

Password management. 

Role management. 

Profile management. 

Authentication and authorization. 

Supported roles: 

Customer. 

Professional. 

Admin. 

A user should only access functionality permitted by their role and ownership of the relevant resource. 

7.2 Service Management 

Responsible for: 

Service category management. 

Professional service registration. 

Service descriptions. 

Professional experience. 

Service availability information. 

Professionals can register for the services they provide. 

7.3 Service Request Management 

Responsible for: 

Creating service requests. 

Selecting service categories. 

Providing issue descriptions. 

Selecting service locations. 

Managing request status. 

Displaying requests to relevant professionals. 

Each request has an independent identifier and lifecycle. 

A customer can create multiple requests, including similar requests. 

Automatic duplicate detection is not part of the MVP. 

7.4 Quotation Management 

Responsible for: 

Professional quotation submission. 

Customer quotation viewing. 

Quotation acceptance. 

Quotation rejection. 

Quotation expiry. 

Quotation history. 

Multiple professionals can submit quotations for the same service request. 

The customer can evaluate these quotations and proceed with one professional at a time. 

### Phase 4 quotation entity

Phase 4 adds the `Quotations` table with `Id`, `ServiceRequestId`,
`ProfessionalProfileId`, `OriginalAmount`, `Description`, `Status`, `SubmittedAt`,
`ExpiresAt`, `CreatedAt`, `UpdatedAt`, and `RowVersion`.

- Foreign keys use `Restrict` delete behavior.
- `OriginalAmount` is positive and stored as `decimal(18,2)`.
- A unique index on `(ProfessionalProfileId, ServiceRequestId)` prevents duplicate original
  quotations while allowing multiple professionals to quote the same request.
- Status values are `Submitted`, `Expired`, `Cancelled`, and `Rejected`.
- Migration `20261229072824_Phase4ProfessionalQuotations` is additive and preserves existing
  ServiceRequest and profile records.

A submitted quotation is immutable. 

7.5 Negotiation Management 

Responsible for: 

Customer negotiation offers. 

Professional negotiation responses. 

Offer acceptance. 

Negotiation history. 

Recording the final mutually agreed amount. 

The original quotation must remain unchanged. 

The final agreed amount must be stored separately from the original quotation. 

Negotiation is allowed until mutual agreement. 

7.6 Inspection Management 

Responsible for: 

Inspection details. 

Inspection fee information. 

Inspection completion. 

Customer decision. 

Inspection fee credit calculation. 

The inspection workflow must support immediate acceptance, deciding later, and rejection. 

7.7 Booking Management 

Responsible for: 

Creating a booking connection. 

Managing booking connection status. 

Maintaining booking history. 

Preventing multiple active booking connections for the same request. 

A request can have multiple historical booking connections, but only one active booking connection at a time. 

Cancelling a booking connection must not cancel the entire service request or unrelated valid quotations. 

7.8 Appointment Management 

Responsible for: 

Professional appointment slot proposals. 

Customer slot selection. 

Appointment confirmation. 

Appointment status. 

Once an appointment is confirmed, customer cancellation is not supported in the MVP. 

7.9 Chat Management 

Responsible for: 

Customer-professional messaging. 

Real-time message delivery. 

Message persistence. 

Chat history. 

Read-only access after booking completion or cancellation. 

Chat history is associated with the relevant booking connection. 

Only the participants of that booking can access its conversation. 

7.10 Payment Management 

Responsible for: 

Recording customer cash payments. 

Recording payment details. 

Tracking payment status. 

Maintaining payment history. 

Online payment collection is not included in the MVP. 

7.11 Commission Management 

Responsible for: 

Calculating the platform commission. 

Tracking commission amounts. 

Recording professional settlements. 

Maintaining commission history. 

The platform commission is 10%. 

Commission information is visible only to administrators. 

Professionals settle commission with ServiceHub in cash. 

The system tracks the amount due and settlement status but does not automatically collect commission. 

7.12 Review and Rating Management 

Responsible for: 

Customer reviews. 

Professional ratings. 

Review display. 

Rating aggregation. 

Reviews and ratings are immutable after submission. 

7.13 Notification Management 

Responsible for: 

New quotation notifications. 

Booking notifications. 

Appointment notifications. 

Request expiry notifications. 

Reminder notifications. 

Other relevant system notifications. 

7.14 Audit Management 

Responsible for recording important administrative and financial operations. 

Audit records should capture: 

User who performed the action. 

Action performed. 

Affected entity. 

Date and time. 

Relevant previous and new values where appropriate. 

 

8. Critical Business Relationship Architecture 

This section describes important relationships that must be preserved in the system design. 

8.1 Service Request, Quotation and Booking Separation 

These three concepts must be separate entities. 

They must not be combined into one database entity. 

CUSTOMER 
   | 
   | Creates 
   v 
SERVICE REQUEST 
   | 
   | Receives multiple quotations 
   | 
   +-------------------+ 
   |                   | 
   v                   v 
QUOTATION 1        QUOTATION 2 
   |                   | 
   v                   v 
PROFESSIONAL 1     PROFESSIONAL 2 
   | 
   | Customer selects quotation 
   v 
BOOKING CONNECTION 
   | 
   v 
APPOINTMENT 
   | 
   v 
SERVICE COMPLETION 

Important Rules 

One customer can create multiple service requests. 

One service request can receive multiple quotations. 

Each quotation belongs to one service request and one professional. 

A quotation has its own lifecycle. 

A booking connection has its own lifecycle. 

A service request has its own lifecycle. 

One service request can have multiple historical booking connections. 

Only one active booking connection is allowed per service request. 

Cancelling one booking connection must not automatically cancel the parent request. 

Other valid quotations must remain available when a booking connection is cancelled. 

8.2 Booking Connection Integrity 

The database should enforce the rule that only one active booking connection can exist for a service request. 

A proposed implementation is a SQL Server filtered unique index on the booking table. 

The index would apply only to active booking statuses. 

The exact active statuses and index condition must be finalized during database design. 

Application-level checks alone are insufficient because two requests may attempt to create booking connections concurrently. 

Database constraints and transaction handling should protect this rule. 

8.3 Quotation Immutability 

Once submitted: 

Original quotation amount cannot be changed. 

Original quotation details cannot be overwritten. 

Negotiation offers must be stored separately. 

Final agreed amount must be stored separately. 

Quotation history must be retained. 

This preserves the original professional offer and the complete negotiation history. 

 

9. Inspection and Financial Architecture 

9.1 Inspection Workflow 

The system must support the following workflow: 

PROFESSIONAL VISITS CUSTOMER 
             | 
             v 
      INSPECTION COMPLETED 
             | 
             v 
      PROFESSIONAL SUBMITS 
          QUOTATION 
             | 
             v 
      CUSTOMER DECISION 
             | 
     +-------+--------+ 
     |       |        | 
     v       v        v 
   ACCEPT  DECIDE   REJECT 
           LATER 
     |       |        | 
     v       v        v 
 Pay only  Collect  Collect 
 quotation inspection inspection 
 amount    fee       fee 
     |       |        | 
     v       v        v 
  Proceed  Customer  Process 
  with     decides   ends 
  booking  later 

9.2 Inspection Fee Rules 

The following rules must be implemented: 

If the customer accepts immediately, only the quotation amount is payable. 

If the customer chooses Decide Later, the inspection fee is collected. 

If the customer rejects after inspection, the inspection fee is collected. 

If the customer accepts within seven days after choosing Decide Later, the payable amount is reduced by 50% of the inspection fee already paid. 

Example 

Assume: 

Quotation amount = ₹5,000. 

Inspection fee = ₹500. 

Customer chooses Decide Later. 

Inspection fee paid: 

₹500 

If the customer accepts within the allowed period: 

Inspection credit = 50% of ₹500 = ₹250. 

Final payable amount: 

₹5,000 - ₹250 = ₹4,750. 

The original quotation amount must remain unchanged. 

9.3 Financial Record Separation 

Financial information should be stored using separate records for: 

Customer payments. 

Inspection fee payments. 

Inspection credits. 

Professional service payments. 

Platform commission. 

Commission settlements. 

Financial records should be auditable and should not be silently overwritten. 

9.4 Commission Calculation 

Platform commission: 

10% of the applicable service amount. 

The exact commission calculation base, including how inspection credits and negotiated amounts affect commission, must be explicitly defined in the financial business rules before implementation. 

Commission settlement is tracked separately from customer payment. 

 

10. Real-Time Communication Architecture 

10.1 Technology 

ASP.NET Core SignalR is proposed for real-time communication. 

SignalR will support: 

Chat. 

Real-time notifications. 

Relevant booking updates. 

Other real-time status updates. 

10.2 Chat Architecture 

CUSTOMER BROWSER 
       | 
       | SignalR Connection 
       | 
       v 
ASP.NET CORE SIGNALR HUB 
       | 
       | Validate booking participation 
       | 
       v 
CHAT APPLICATION SERVICE 
       | 
       v 
SQL SERVER 
       | 
       v 
PERSISTED CHAT MESSAGE 
       | 
       v 
PROFESSIONAL BROWSER 

10.3 Chat Rules 

Chat is associated with a booking connection. 

Only the customer and professional involved in that booking can access the chat. 

Message history must be persisted in SQL Server. 

Messages must not be edited in the MVP. 

Chat remains available after completion or cancellation. 

After completion or cancellation, chat becomes read-only. 

Users must not gain access simply by knowing a conversation or booking ID. 

Authorization must validate the authenticated user's participation in the relevant booking. 

 

11. Background Processing Architecture 

11.1 Purpose 

Certain ServiceHub operations must execute automatically without requiring a user to open the application. 

Examples include: 

Automatically closing expired service requests. 

Expiring quotations. 

Sending reminders. 

Processing pending booking timeouts. 

Generating relevant notifications. 

11.2 Proposed Technology 

Hangfire is proposed for persistent background job processing. 

It provides persistent job storage and scheduling. 

An alternative is ASP.NET Core BackgroundService with a database-backed job mechanism. 

A simple in-memory timer should not be used as the only mechanism for important scheduled operations because application restarts may interrupt scheduled work. 

11.3 Background Operations 

Operation 

Trigger 

Close service request 

Seven-day request expiry 

Expire quotation 

Quotation validity expires 

Send reminder 

Configured reminder time 

Handle pending booking timeout 

Configured timeout 

Send expiry notification 

Request or quotation expiry 

11.4 Important Rules 

Background jobs must be safe to execute more than once. 

Job execution must verify the current database status before changing records. 

Jobs must not cancel confirmed appointments. 

Request expiry must not accidentally cancel an existing booking. 

Job failures should be logged. 

Important financial and lifecycle changes must be auditable. 

The exact timing and trigger conditions must follow the approved business rules. 

 

12. External Integration Architecture 

12.1 Location and Maps 

Proposed technologies: 

Leaflet. 

OpenStreetMap. 

Photon Geocoding API. 

Responsibilities 

Display maps. 

Search addresses. 

Allow customers to select service locations. 

Convert selected addresses into coordinates. 

Store latitude and longitude. 

Location Rules 

Customers select the service location. 

The selected location's coordinates are stored. 

Continuous customer GPS tracking is not required. 

Straight-line distance calculation is sufficient for the MVP. 

Location-based request distribution or radius broadcasting is future scope. 

12.2 Email Integration 

Email integration may be used for: 

OTP verification. 

Account-related communication. 

Important booking notifications. 

Other necessary transactional emails. 

The email provider should be replaceable through an application-level abstraction. 

12.3 File Storage 

File storage may support: 

Profile images. 

Professional documents. 

Service-related images. 

Other permitted attachments. 

The storage implementation should be abstracted so that local storage or cloud storage can be used without changing business logic. 

File uploads must have appropriate size, file type, and content validation. 

 

13. Authentication and Security Architecture 

13.1 Authentication 

ASP.NET Core Identity with JWT authentication is proposed. 

The system should support: 

Registration. 

Login. 

Password hashing. 

Token generation. 

Token validation. 

Role-based authorization. 

13.2 User Roles 

Role 

Access 

Customer 

Customer features 

Professional 

Professional features 

Admin 

Administrative features 

13.3 Authorization 

Role-based authorization alone is not sufficient. 

The system must also implement resource-level authorization. 

Examples: 

A customer can access only their own service requests. 

A professional can access only permitted requests and their own quotations. 

Only relevant booking participants can access a chat. 

Only administrators can access platform-wide commission information. 

Only authorized administrators can perform administrative operations. 

13.4 Security Requirements 

Use HTTPS. 

Store passwords securely using Identity. 

Validate JWT tokens. 

Apply role-based authorization. 

Apply resource-level authorization. 

Validate all incoming data. 

Prevent unauthorized object access. 

Validate file uploads. 

Avoid exposing sensitive information in API responses. 

Store secrets outside source control. 

Log important security events. 

Apply appropriate rate limits to sensitive endpoints. 

 

14. Database Architecture 

14.1 Database Technology 

Microsoft SQL Server will be used as the primary relational database. 

Entity Framework Core will be used as the ORM. 

14.2 Database Organization 

The database will logically organize information into the following areas. 

Area 

Data 

Identity 

Users, roles, authentication 

Customers 

Customer profiles 

Professionals 

Professional profiles 

Services 

Categories and professional services 

Locations 

Service addresses and coordinates 

Requests 

Customer service requests 

Quotations 

Professional quotations 

Negotiations 

Negotiation offers and history 

Inspections 

Inspection records and fees 

Bookings 

Booking connections 

Appointments 

Appointment slots and confirmations 

Chat 

Chat messages 

Notifications 

User notifications 

Payments 

Customer payment records 

Commissions 

Commission records and settlements 

Reviews 

Customer reviews and ratings 

Audit 

Audit logs 

14.3 Database Design Principles 

Use primary keys for all major entities. 

Use foreign keys to enforce relationships. 

Apply appropriate unique constraints. 

Apply indexes for frequently queried columns. 

Use transactions for critical business workflows. 

Use concurrency control where necessary. 

Preserve historical records. 

Avoid destructive updates to financial information. 

Store timestamps consistently, preferably in UTC. 

Use appropriate decimal precision for financial values. 

14.4 Data Integrity 

Important business constraints should be enforced at both the application and database levels wherever practical. 

Examples: 

One active booking connection per request. 

One quotation belongs to one professional and one request. 

A review belongs to an eligible completed service. 

Commission settlements must reference valid commission records. 

Financial records must retain their history. 

The complete database schema will be documented separately in the Database Design Document. 

 

15. API Communication Architecture 

15.1 Communication Pattern 

The React frontend will communicate with the backend through REST APIs. 

SignalR will handle real-time communication. 

REACT FRONTEND 
      | 
      +------------------------+ 
      |                        | 
      v                        v 
   REST API                SIGNALR 
      |                        | 
      v                        v 
ASP.NET CORE API          SIGNALR HUB 
      |                        | 
      +-----------+------------+ 
                  | 
                  v 
          APPLICATION LAYER 
                  | 
                  v 
             DOMAIN LAYER 
                  | 
                  v 
          INFRASTRUCTURE LAYER 
                  | 
                  v 
              SQL SERVER 

15.2 API Design Principles 

Use resource-oriented REST endpoints. 

Use appropriate HTTP methods. 

Use appropriate HTTP status codes. 

Use DTOs instead of exposing database entities. 

Validate incoming requests. 

Return consistent error responses. 

Support pagination for large collections. 

Apply authorization to protected endpoints. 

Version APIs when necessary. 

Document endpoints using Swagger/OpenAPI. 

15.3 Example API Groups 

/api/auth 
/api/customers 
/api/professionals 
/api/services 
/api/service-requests 
/api/quotations 
/api/negotiations 
/api/inspections 
/api/bookings 
/api/appointments 
/api/chat 
/api/notifications 
/api/payments 
/api/commissions 
/api/reviews 
/api/admin 

The detailed endpoint list will be maintained in the API Specification Document. 

 

16. Transaction and Concurrency Architecture 

Some ServiceHub operations involve multiple database changes and must be treated as a single business transaction. 

Examples: 

Accepting a quotation and creating a booking connection. 

Cancelling a booking connection and updating the related quotation status. 

Recording an inspection fee and creating the corresponding financial records. 

Recording a customer payment and calculating commission. 

Recording commission settlement. 

16.1 Transaction Requirements 

Related database changes must succeed or fail together. 

Concurrent quotation acceptance attempts must not create multiple active booking connections. 

Financial records must not be duplicated because of repeated requests. 

Background jobs must safely handle concurrent state changes. 

Use database transactions and appropriate concurrency controls. 

16.2 Recommended Safeguards 

SQL Server unique constraints. 

Filtered unique indexes. 

EF Core transactions. 

Optimistic concurrency where appropriate. 

Idempotency for sensitive operations where necessary. 

 

17. Notification and Event Architecture 

ServiceHub should generate notifications when important business events occur. 

Examples: 

Event 

Notification Recipient 

New quotation submitted 

Customer 

Quotation accepted 

Professional 

Quotation rejected 

Relevant professional 

Negotiation offer received 

Other participant 

Booking connection created 

Customer and professional 

Appointment proposed 

Customer 

Appointment confirmed 

Customer and professional 

Request expires 

Customer 

Commission settlement recorded 

Admin / relevant professional, as permitted 

Notifications should be persisted in the database. 

17.1 Reliability Consideration 

For important operations, a notification should not be permanently lost if the application fails between saving a business change and sending the notification. 

A transactional outbox pattern is a proposed reliability enhancement. 

It can be considered during implementation based on the final requirements and complexity. 

 

18. Deployment Architecture 

18.1 Proposed Deployment Components 

                USERS 
                   | 
                   v 
             WEB BROWSER 
                   | 
                   v 
             REACT FRONTEND 
                   | 
                   v 
            ASP.NET CORE API 
                   | 
          +--------+--------+ 
          |                 | 
          v                 v 
      SIGNALR HUB       BACKGROUND JOBS 
          |                 | 
          +--------+--------+ 
                   | 
                   v 
              SQL SERVER 
                   | 
                   v 
           PERSISTENT STORAGE 

18.2 Deployment Components 

Component 

Responsibility 

React Frontend 

User interface 

ASP.NET Core API 

Business application 

SignalR 

Real-time communication 

SQL Server 

Persistent database 

Background Processing 

Scheduled operations 

File Storage 

Uploaded files 

18.3 Containerization 

Docker is proposed for packaging the application components. 

For the MVP, deployment can remain relatively simple. 

Microservices and Kubernetes are not required. 

The final deployment environment and hosting provider will be selected separately. 

 

19. Testing Architecture 

Testing will be organized into three main categories. 

19.1 Unit Testing 

Technology: xUnit. 

Purpose: 

Test domain business rules. 

Test application use cases. 

Test commission calculations. 

Test inspection fee calculations. 

Test quotation expiry logic. 

Test booking status transitions. 

19.2 Integration Testing 

Purpose: 

Test API endpoints. 

Test database interactions. 

Test authentication. 

Test authorization. 

Test transactional workflows. 

Test background processing. 

19.3 Architecture Testing 

Purpose: 

Verify dependency rules. 

Prevent unwanted project references. 

Ensure Domain remains independent. 

Maintain architectural boundaries. 

19.4 Critical Business Scenarios 

The following scenarios must receive special testing attention: 

Multiple professionals submitting quotations for one request. 

Customer rejecting one quotation while others remain available. 

Customer accepting one quotation. 

Preventing two active booking connections for one request. 

Cancelling a booking connection without cancelling the request. 

Preserving quotation history. 

Correct inspection fee calculation. 

Correct inspection credit calculation. 

Correct commission calculation. 

Preventing cancellation after appointment confirmation. 

Making chat read-only after completion or cancellation. 

Preventing unauthorized chat access. 

Correct automatic request and quotation expiry. 

Preventing duplicate financial records. 

 

20. Architecture Risks and Mitigation 

Risk 

Mitigation 

Multiple professionals selected simultaneously 

Database constraints and transactions 

Quotation history overwritten 

Immutable quotation records 

Incorrect inspection fee calculation 

Dedicated financial records and unit tests 

Incorrect commission calculation 

Centralized commission calculation logic 

Unauthorized chat access 

Booking participant authorization 

Background job lost after restart 

Persistent background job storage 

Duplicate financial records 

Transactions and idempotency 

Request expiry affects active booking 

Independent request and booking lifecycles 

Lost notifications 

Consider transactional outbox 

Unauthorized administrative access 

Role and resource-level authorization 

Invalid file uploads 

File validation and storage controls 

Complex business logic inside controllers 

Application-layer use cases 

 

21. MVP Scope and Future Architecture Considerations 

21.1 Included in MVP 

Customer registration and login. 

Professional registration and login. 

Admin functionality. 

Service category management. 

Professional service management. 

Customer service requests. 

Multiple professional quotations per request. 

Quotation comparison. 

Quotation acceptance and rejection. 

Negotiation. 

Inspection workflow. 

Inspection fee and credit calculation. 

Booking connection management. 

Appointment scheduling. 

Real-time chat. 

Notifications. 

Cash payment recording. 

10% commission tracking. 

Cash commission settlement recording. 

Reviews and ratings. 

Audit logs. 

Location selection and coordinate storage. 

21.2 Excluded from MVP 

The following features are future scope: 

AI-based features. 

Automatic duplicate or similar request detection. 

Location-radius-based request broadcasting. 

Revisit and service-guarantee workflows. 

Additional-work quotation modification. 

Automatic online payment collection. 

Microservices architecture. 

Kubernetes-based orchestration. 

These features should not be introduced into the MVP without an explicit scope change. 

 

22. Proposed Architecture Decision Records (ADRs) 

The following decisions are proposed for formal approval. 

ADR 

Decision 

Proposed Choice 

ADR-01 

Overall architecture 

Modular Monolith 

ADR-02 

Backend architecture 

Four-layer architecture 

ADR-03 

Backend project organization 

Four separate backend projects 

ADR-04 

Frontend framework 

React + TypeScript 

ADR-05 

UI framework 

Material UI 

ADR-06 

Backend framework 

ASP.NET Core Web API 

ADR-07 

Database 

SQL Server 

ADR-08 

ORM 

Entity Framework Core 

ADR-09 

Authentication 

ASP.NET Core Identity + JWT 

ADR-10 

API communication 

REST 

ADR-11 

Real-time communication 

SignalR 

ADR-12 

Background processing 

Hangfire 

ADR-13 

Maps 

Leaflet + OpenStreetMap 

ADR-14 

Geocoding 

Photon 

ADR-15 

Testing 

xUnit 

ADR-16 

Deployment packaging 

Docker 

Each ADR should eventually contain: 

Decision ID. 

Context. 

Problem being addressed. 

Options considered. 

Selected option. 

Reason for selection. 

Consequences. 

Status. 

 

23. Implementation Readiness 

Before starting development, the following documents should be completed. 

Document 

Purpose 

Status 

Business Analysis 

Business requirements and decisions 

Completed 

Software Requirements Specification 

Functional and non-functional requirements 

Completed 

System Architecture 

Overall technical architecture 

Proposed 

Database Design 

Entities, attributes, relationships and constraints 

Pending 

ER Diagram 

Database relationship visualization 

Pending 

API Specification 

Endpoint definitions and contracts 

Pending 

Business Rules Document 

Detailed business rules and state transitions 

To be finalized 

UI/UX Design 

Screen structure and user journeys 

Pending 

Testing Strategy 

Test scenarios and quality requirements 

Pending 

Deployment Design 

Hosting and deployment details 

Pending 

Development should begin only after the required architecture and database decisions have been reviewed. 

 

24. Next Phase – Database Design 

After reviewing and approving the System Architecture, the next phase will be Database Design. 

The database design phase will cover: 

Complete entity identification. 

Entity attributes. 

Primary keys. 

Foreign keys. 

One-to-one relationships. 

One-to-many relationships. 

Many-to-many relationships. 

Entity relationship diagram. 

Status enums. 

Database constraints. 

Unique indexes. 

Financial data relationships. 

Quotation and negotiation history. 

Booking connection relationships. 

Inspection fee and credit records. 

Payment and commission records. 

Audit log structure. 

Indexing strategy. 

The database design must preserve all confirmed ServiceHub business rules. 

 

25. Conclusion 

ServiceHub will use a Modular Monolith architecture with a layered ASP.NET Core backend, a React frontend, and SQL Server as its primary database. 

The architecture separates business responsibilities, supports real-time communication, preserves financial and operational history, and provides a structured foundation for future development. 

The most important architectural principle is maintaining independent lifecycles for service requests, quotations, and booking connections. 

This is essential to support ServiceHub's multiple-professional quotation workflow while ensuring that only one active professional-booking connection exists for a request at a time. 

The architecture is designed to support the MVP without introducing unnecessary infrastructure complexity, while keeping the system maintainable and extensible. 

 

 

Appendix A – Architecture Clarifications and Additional Decisions 

Status: Proposed – Pending Approval 

Purpose: Supplement the existing system architecture with additional implementation-level architectural decisions. 

A.1 Background Processing Architecture 

The MVP shall use ASP.NET Core BackgroundService for scheduled and time-dependent operations. 

Hangfire is not required for the MVP. 

The background service shall use database-backed polling to identify operations that are due for execution. 

Responsibilities 

Automatically close ServiceRequests after their expiry period when no quotations have been received. 

Expire quotations according to their validity. 

Process pending booking reminders. 

Process booking action timeouts. 

Execute other scheduled workflow operations. 

Reliability Requirements 

The background processing implementation must: 

Persist due dates and processing states in the database. 

Recover pending operations after application restarts. 

Avoid processing the same operation multiple times. 

Maintain execution timestamps and relevant processing status. 

Log failures for troubleshooting. 

Use transactional updates wherever necessary. 

A.2 BookingConnection and Appointment Separation 

BookingConnection and Appointment must be represented as separate domain entities. 

BookingConnection responsibilities: 

Represent the customer's connection with a selected professional. 

Track the booking workflow. 

Maintain the relationship between a ServiceRequest and a selected quotation. 

Support historical booking connections. 

Enforce the one-active-booking-per-request rule. 

Appointment responsibilities: 

Store the scheduled service appointment. 

Track appointment status. 

Store the confirmed appointment date and time. 

Maintain appointment-specific lifecycle information. 

The Appointment lifecycle must not be used as a substitute for BookingConnection lifecycle management. 

A.3 Identity and Profile Architecture 

ASP.NET Core Identity shall manage authentication and user identity. 

CustomerProfile and ProfessionalProfile shall be separate domain entities associated with the same identity account. 

This allows one user to operate as both a customer and a professional without creating separate login accounts. 

A.4 Financial Architecture 

Financial operations must maintain traceability. 

The architecture shall distinguish between: 

Customer payments. 

Payment allocations. 

Payment refunds and reversals. 

Professional commission obligations. 

Commission settlements. 

Commission settlement allocations. 

A commission settlement may cover multiple commission obligations. 

Settlement allocation records shall identify the amount allocated to each obligation. 

Original payment and settlement records must not be overwritten to represent refunds, reversals, or corrections. 

A.5 Inspection Architecture 

Each quotation may have zero or one InspectionRecord. 

The relationship must be enforced at the database level. 

The MVP does not support repeated inspections or revisit workflows. 

A.6 Database Constraints 

The database shall enforce important business invariants wherever practical. 

Examples include: 

Unique InspectionRecord per quotation. 

Unique Appointment per BookingConnection. 

At most one active BookingConnection per ServiceRequest. 

Unique commission obligation per applicable booking. 

Appropriate unique constraints for reviews. 

Valid foreign-key relationships between financial records. 

The active BookingConnection constraint shall be implemented using a filtered unique index on ServiceRequestId for the approved active statuses. 

A.7 Architectural Decision Status 

The following decisions are proposed and require approval: 

Decision 

Proposed Approach 

Background processing 

ASP.NET Core BackgroundService 

Scheduled operation persistence 

Database-backed polling 

Multiple user profiles 

One identity with separate profiles 

Inspection relationship 

Zero or one inspection per quotation 

Appointment relationship 

One appointment per booking connection 

Commission settlement 

Full settlement only 

Settlement allocation 

Separate junction table 

Payment corrections 

Separate refund/reversal records 

Active booking restriction 

Filtered unique database index 

These clarifications supplement the existing architecture. They do not change the overall Modular Monolith architecture or the selected technology stack. 

 

 