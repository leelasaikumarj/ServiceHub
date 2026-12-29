SERVICEHUB 

## Phase 3 implementation note

Phase 3 adds customer-owned service requests for existing active catalogue services. Each request
stores its selected address and coordinates as a request-bound snapshot; reusable saved locations,
map selection and Photon geocoding remain in Phase 4. Requests start Open, can be cancelled by
their owner while open, and close after seven days without a response. Quotation, booking,
appointment, inspection scheduling and file-upload workflows are not part of this phase.

## Phase 2 implementation note

The catalogue separates categories, individual services and professional-service associations.
Administrators manage the catalogue; anyone can browse active categories and services; professionals
manage their own associations. The SRS describes a professional-configured fee for each listing,
but the consistency review calls for confirmation of the final model. Phase 2 does not implement
inspection-fee fields or payment behavior; this note does not change the underlying requirements.
The development catalogue currently includes Plumbing, Electrical, Cleaning, Painting, Carpentry
and Appliance Repair with eight sample services each. These examples do not establish new business rules.

SOFTWARE REQUIREMENTS SPECIFICATION (SRS) 

Project Name: ServiceHub 

Document Type: Software Requirements Specification 

Document Version: 1.0 

Document Status: Draft – Phase 1 Requirement Analysis 

Project Type: Full-Stack Web Application 

Development Approach: Incremental and Agile-inspired 

Architecture Direction: Pragmatic Layered Architecture / Modular Monolith 

Target: Production-oriented MVP 

 

DOCUMENT CONTROL 

1. Document Purpose 

This document defines the functional requirements, non-functional requirements, business rules, workflows, user roles, system constraints, MVP scope, and future enhancements of ServiceHub. 

It serves as the primary reference for: 

Business analysis. 

System architecture. 

Database design. 

API design. 

Backend development. 

Frontend development. 

Integration and testing. 

Deployment. 

All development activities must follow the requirements documented here. 

Any modification to a confirmed business requirement must be discussed and approved before implementation. 

2. Requirement Classification 

Requirements are classified into three categories. 

Classification 

Meaning 

CONFIRMED 

Requirement or business rule explicitly agreed upon 

PROPOSED 

Recommended technical or functional approach awaiting approval 

PENDING 

Business or technical decision requiring clarification 

FUTURE SCOPE 

Approved feature that will not be implemented in the MVP 

 

3. PROJECT OVERVIEW 

3.1 Introduction 

ServiceHub is a service marketplace that connects customers who require services with independent professionals who provide those services. 

Examples of services include: 

Plumbing. 

Electrical repairs. 

Carpentry. 

AC servicing and repairs. 

Painting. 

Cleaning. 

Appliance repairs. 

Other home and personal services. 

The platform enables customers to create service requests, receive quotations from multiple professionals, compare prices, negotiate, select professionals, schedule appointments, communicate, complete services, and make payments. 

Professionals can register their services, specify inspection fees, receive service requests, submit quotations, negotiate with customers, perform services, and manage their earnings. 

Administrators manage and monitor the overall platform. 

3.2 Problem Statement 

Unlike physical products, services generally do not have fixed prices. 

The cost of a service depends on: 

Nature of the problem. 

Complexity of the work. 

Materials required. 

Time required. 

Professional experience. 

Location. 

Actual condition of the issue. 

For example, a customer experiencing water leakage might not know the exact cause or repair cost. 

Different professionals may provide different quotations for the same problem. 

A customer should therefore have the opportunity to compare multiple quotations before selecting a professional. 

3.3 Proposed Solution 

ServiceHub introduces a quotation-based service marketplace. 

The central workflow is: 

One Customer Request → Multiple Professionals → Multiple Independent Quotations → Comparison and Negotiation → Customer Selection → Booking → Service Completion → Payment. 

The customer does not need to select a professional before receiving quotations. 

Multiple professionals can independently respond to the same request. 

The customer can reject some quotations, postpone others, negotiate and eventually proceed with a professional. 

Only one active professional-booking connection is permitted per service request at a time. 

If that connection is cancelled before appointment confirmation, the customer can consider the remaining quotations. 

The original request and quotation history must be preserved. 

3.4 Core Product Objective 

Build a reliable and maintainable platform that: 

Makes service pricing more transparent. 

Allows customers to compare multiple professionals. 

Enables professionals to independently quote their prices. 

Supports negotiation between customers and professionals. 

Provides structured inspection and quotation workflows. 

Simplifies appointment scheduling. 

Provides booking-specific communication. 

Maintains transparent payment and commission records. 

Supports two-way ratings. 

Provides administrators with platform-level monitoring. 

 

4. PROJECT SCOPE 

4.1 MVP Scope 

The MVP will include: 

Customer registration and login. 

Professional registration and login. 

Role-based authorization. 

Customer and professional profiles. 

Multiple services per professional. 

Inspection fee management. 

Basic location management. 

Professional service discovery. 

Customer service requests. 

Request broadcasting. 

Multiple independent quotations. 

Quotation comparison. 

Accept, Reject and Decide Later actions. 

Quotation negotiation. 

Inspection workflow. 

Seven-day inspection quotation validity. 

Appointment slot proposal and selection. 

One-hour reminder. 

Three-hour scheduling timeout. 

Booking confirmation. 

Booking-specific SignalR chat. 

In-app notifications. 

Work completion confirmation. 

Cash payments. 

10% platform commission. 

Professional commission settlement tracking. 

Two-way reviews and ratings. 

Admin dashboard. 

Audit logging. 

4.2 Future Scope 

The following features are approved for future development: 

Advanced location-based request broadcasting. 

Customer-configurable request radius. 

Dynamic geographical broadcasting. 

Seven-day service guarantee and revisit functionality. 

Online payment gateway. 

Automated commission collection. 

Appointment rescheduling. 

Alternative appointment slot requests. 

Advanced cancellation management. 

Dispute resolution. 

Advanced professional verification and KYC. 

Advanced duplicate-request detection. 

Additional notification channels. 

Advanced analytics. 

Advanced location and route calculations. 

AI-assisted service classification and recommendations. 

Review editing, if approved later. 

Future features must not be implemented in the MVP without explicit approval. 

 

5. TECHNOLOGY STACK 

The following technology stack has been selected. 

Layer 

Technology 

Frontend 

React 

Frontend Language 

TypeScript 

UI Framework 

Material UI 

Backend 

ASP.NET Core Web API 

Backend Language 

C# 

Database 

Microsoft SQL Server 

ORM 

Entity Framework Core 

Authentication 

ASP.NET Core Identity 

Authorization 

JWT and Role-Based Authorization 

Real-Time Communication 

SignalR 

API Documentation 

Swagger / OpenAPI 

Maps 

Leaflet 

Map Data 

OpenStreetMap 

Geocoding 

Photon 

Version Control 

Git and GitHub 

Containerization 

Docker 

Deployment 

Cloud Platform 

Technology Constraints 

Use SQL Server as the primary database. 

Use EF Core for database operations. 

Use React with TypeScript. 

Use Material UI for frontend components. 

Use SignalR for real-time communication. 

Keep frontend and backend as separate applications. 

Prefer a modular monolith. 

Do not introduce microservices unnecessarily. 

Verify installed SDKs before project creation. 

Use compatible and supported package versions. 

 

6. USER ROLES AND PERMISSIONS 

ServiceHub has three platform roles. 

6.1 Customer 

Customers use ServiceHub to discover professionals and request services. 

Account Management 

Customers must be able to: 

Register. 

Log in. 

Log out. 

Manage personal profiles. 

Update contact information. 

Manage saved service locations. 

Service Discovery 

Customers must be able to: 

Search for services. 

View professionals. 

View professional profiles. 

View professional experience. 

View ratings. 

View inspection fees. 

View distance information. 

Filter and sort professionals. 

Service Requests 

Customers must be able to: 

Create service requests. 

Describe problems. 

Upload relevant images. 

Select service locations. 

View active requests. 

View request history. 

Create multiple independent requests. 

Quotation Management 

Customers must be able to: 

Receive multiple quotations. 

Compare quotations. 

View professional information. 

Accept quotations. 

Reject quotations. 

Decide later. 

Negotiate prices. 

View quotation history. 

View expired and cancelled quotations. 

Booking Management 

Customers must be able to: 

Receive appointment slots. 

Select one appointment slot. 

View confirmed appointments. 

Access booking-specific chat. 

View booking history. 

Completion and Payments 

Customers must be able to: 

Review completed work. 

Confirm work completion. 

Submit ratings. 

Submit feedback. 

View payable amounts. 

Confirm cash payments. 

View payment history. 

 

6.2 Professional 

Professionals provide services through ServiceHub. 

Account Management 

Professionals must be able to: 

Register. 

Log in. 

Log out. 

Manage profiles. 

Maintain service locations. 

Update experience information. 

Professional registration must not require mandatory admin approval in the MVP. 

Service Management 

Professionals must be able to: 

Register multiple services. 

Add service descriptions. 

Specify inspection fees separately for each service. 

Update service information. 

Activate or deactivate services. 

Every registered service must have an inspection fee. 

Request Management 

Professionals must be able to: 

Receive relevant service requests. 

View request details. 

Submit quotations. 

Participate in negotiation. 

View quotation history. 

Track quotation status. 

Booking Management 

Professionals must be able to: 

View accepted quotations. 

Propose multiple appointment slots. 

View confirmed appointments. 

Access customer information after appointment confirmation. 

Access booking-specific chat. 

Mark work as completed. 

Earnings and Commission 

Professionals must be able to: 

View completed services. 

View customer payments. 

View total earnings. 

View commission generated. 

View commission payments made to ServiceHub. 

View outstanding commission. 

View commission settlement history. 

Feedback 

Professionals must be able to: 

View customer ratings. 

Submit ratings for customers after payment confirmation. 

 

6.3 Admin 

Admin manages the overall ServiceHub platform. 

Account Management 

Admin must be able to: 

View customer accounts. 

View professional accounts. 

Manage accounts where permitted. 

Deactivate accounts where authorised. 

Service Management 

Admin must be able to: 

Manage service categories. 

View professional service listings. 

Monitor service listings. 

Marketplace Monitoring 

Admin must be able to: 

Monitor service requests. 

Monitor quotations. 

Monitor bookings. 

View payment records. 

Monitor platform activity. 

Financial Monitoring 

Admin must be able to: 

View commission generated. 

View professional commission balances. 

View commission payments. 

Monitor outstanding commission. 

View financial reports. 

Review Management 

Admin must be able to: 

View ratings. 

View customer feedback. 

Monitor professional feedback. 

Audit 

Admin actions involving important administrative and financial operations must be recorded. 

 

7. AUTHENTICATION AND AUTHORIZATION REQUIREMENTS 

7.1 Registration 

The system must support: 

Customer registration. 

Professional registration. 

Login. 

Logout. 

Secure password hashing. 

Password reset. 

JWT authentication. 

Refresh-token handling. 

Role-based authorization. 

7.2 Account and Role Model 

The agreed direction is to support multiple platform roles under one account where applicable. 

A user may have customer and professional capabilities. 

The final identity and role representation must be established during database design. 

7.3 Authorization 

The backend must ensure: 

Customers cannot access another customer's private information. 

Professionals cannot access unauthorised requests. 

Professionals cannot access another professional's bookings. 

Only booking participants can access booking chats. 

Admin endpoints are restricted to authorised administrators. 

7.4 Security 

Use: 

Secure password hashing. 

JWT authentication. 

Refresh-token security. 

Role-based authorization. 

Resource-level authorization. 

Input validation. 

Secure configuration. 

Environment-based secrets. 

Appropriate CORS policies. 

Email OTP verification can be evaluated during authentication implementation. 

 

8. PROFESSIONAL SERVICE MANAGEMENT 

A professional can register multiple services. 

Example: 

Service 

Inspection Fee 

Plumbing 

₹200 

Bathroom Repairs 

₹300 

Water Tank Repairs 

₹250 

Each professional service listing must contain: 

Professional reference. 

Service category. 

Service name. 

Description. 

Inspection fee. 

Experience information. 

Active/inactive status. 

Availability information. 

Business Rules 

A professional can register multiple services. 

Every registered service requires an inspection fee. 

Different services can have different inspection fees. 

Customers should be able to view inspection fees. 

Professionals can update service information. 

Professionals can activate or deactivate listings. 

Service pricing is quotation-based. 

Fixed MRP pricing is not required. 

 

9. LOCATION MANAGEMENT AND SERVICE DISCOVERY 

9.1 Customer Location 

Customers must be able to: 

Search for a location. 

Enter a service address. 

Select a location using a map. 

Adjust a map marker. 

Save service locations. 

Technology: 

Leaflet. 

OpenStreetMap. 

Photon geocoding. 

The system stores the selected service location's latitude and longitude. 

Continuous GPS tracking is not required. 

9.2 Professional Location 

Professionals must maintain their service location or operating area. 

9.3 Service Discovery 

Customers should be able to discover relevant professionals. 

Professional cards should display: 

Name. 

Profile image. 

Services. 

Experience. 

Rating. 

Distance. 

Inspection fee. 

Default sorting should be nearest professionals first where location data is available. 

Customers should have filters for: 

Price or quotation amount. 

Inspection fee. 

Experience. 

Distance. 

Rating. 

9.4 Advanced Request Broadcasting 

Advanced geographical request broadcasting is Future Scope. 

The MVP should retain basic location management and discovery capabilities. 

The exact location eligibility logic for MVP request broadcasting remains pending. 

 

10. SERVICE REQUEST MANAGEMENT 

This is one of the core modules. 

10.1 Request Creation 

A customer must be able to: 

Select a service category. 

Describe the problem. 

Add relevant details. 

Upload images if required. 

Select a service location. 

Submit the request. 

Each request must receive a unique identifier. 

10.2 Request Broadcasting 

When a customer creates a request, the system must make it available to relevant professionals according to the approved eligibility rules. 

The exact broadcasting eligibility criteria and location-based filtering for the MVP remain pending. 

10.3 Multiple Professionals 

Multiple professionals must be able to receive the same request. 

Multiple professionals must be able to submit independent quotations. 

A customer must not be forced to select one professional before receiving quotations. 

10.4 Request Expiry 

Every service request has a seven-day validity period. 

After seven days: 

Request changes to Closed. 

It is no longer available as an active request. 

Customer can view it in history. 

Associated records are retained. 

The request is not deleted. 

Closing a request does not automatically mean that the service was completed. 

10.5 No Quotation Received 

If no professional submits a quotation: 

The request remains active. 

Customer receives a notification if no quotations arrive. 

After seven days, the request automatically closes. 

Customer can create another request if the problem remains. 

10.6 Multiple Requests 

Customers can create multiple service requests. 

The MVP must not: 

Automatically identify similar problems. 

Block potentially duplicate requests. 

Warn customers based on assumed similarity. 

Every request must maintain an independent ID, lifecycle, quotations and history. 

Advanced duplicate detection is Future Scope. 

 

11. QUOTATION MANAGEMENT 

Quotation management is the central business functionality of ServiceHub. 

11.1 Professional Quotation Submission 

A professional can submit: 

Quotation amount. 

Work description. 

Expected work details. 

Relevant conditions. 

The quotation must be linked to: 

Service request. 

Professional. 

Relevant professional service. 

Each professional quotation must remain independent. 

11.2 Customer Quotation Comparison 

Customers can compare quotations using: 

Lowest quotation. 

Highest quotation. 

Inspection fee. 

Professional rating. 

Experience. 

Distance. 

Quotation cards should display: 

Professional name. 

Rating. 

Experience. 

Inspection fee. 

Quotation amount. 

Work description. 

Relevant service information. 

11.3 Customer Actions 

Customers have three primary quotation actions. 

Accept 

Customer chooses to proceed with the professional. 

Reject 

Customer rejects the quotation. 

A rejected quotation cannot be accepted again. 

Decide Later 

Customer postpones the decision. 

The quotation remains available while valid. 

11.4 Multiple Quotation Acceptance Rule 

Customers can accept quotations one after another. 

However, only one active professional-booking connection is allowed per service request at a time. 

Example: 

Professional 

Quotation 

Customer Action 

A 

₹2,000 

Reject 

B 

₹1,500 

Decide Later 

C 

₹2,200 

Accept 

D 

₹1,800 

Decide Later 

Professional C enters the booking process. 

If C's booking connection is cancelled before appointment confirmation: 

C's quotation becomes Cancelled. 

C's quotation does not become Rejected. 

B and D remain available. 

Customer can proceed with another professional. 

Original request is retained. 

The customer does not need to create another request. 

11.5 Quotation Immutability 

A professional's submitted quotation cannot be arbitrarily modified. 

Once the quotation is submitted, its original amount remains unchanged. 

Additional work identified later is considered future scope and cannot automatically modify the existing quotation. 

11.6 Quotation Statuses 

The system should distinguish between: 

Status 

Meaning 

Submitted 

Professional submitted quotation 

Negotiating 

Counteroffers are being exchanged 

Agreed 

Both parties agreed on an amount 

Accepted 

Customer accepted the quotation to proceed 

Rejected 

Customer rejected quotation 

Cancelled 

Accepted quotation's booking connection was cancelled 

Expired 

Quotation validity ended 

The final status transitions must be designed carefully during architecture and database design. 

 

12. QUOTATION NEGOTIATION 

Quotation negotiation is included in the MVP. 

12.1 Objective 

Allow customers and professionals to negotiate the service price before proceeding. 

12.2 Example 

Professional initially quotes ₹2,000. 

Customer proposes ₹1,700. 

Professional proposes ₹1,900. 

Customer proposes ₹1,800. 

Professional accepts ₹1,800. 

Final mutually agreed amount: ₹1,800. 

12.3 Business Rules 

Both parties can submit counteroffers. 

Each counteroffer must be independently recorded. 

Previous offers must be retained. 

Both parties can accept the latest valid offer. 

Once mutually accepted, the final agreed amount becomes immutable. 

The original quotation must remain available in history. 

Negotiation must be associated with the relevant request and professional. 

Negotiation must respect the quotation and request validity periods. 

The negotiation history must never be overwritten. 

The exact negotiation interface and offer-expiry mechanics will be finalised during API and UI design. 

 

13. INSPECTION AND QUOTATION WORKFLOW 

This is an important ServiceHub business feature. 

A customer may not know the exact nature of a problem or the required repair cost. 

The professional therefore visits the customer, inspects the issue and submits an actual repair quotation. 

13.1 Inspection Fee 

Every professional service listing has an inspection fee. 

The fee is specified by the professional while registering the service. 

Different services can have different inspection fees. 

13.2 Inspection Workflow 

Customer creates a service request. 

Professional receives the request. 

Professional visits the customer. 

Professional inspects the issue. 

Professional submits the repair quotation. 

Customer chooses one of three options. 

OPTION A: ACCEPT IMMEDIATELY 

Suppose: 

Repair quotation: ₹2,000. 

Inspection fee configured: ₹500. 

Customer accepts immediately. 

Rules: 

No separate inspection fee is collected. 

Customer pays only the quotation amount. 

Final payable amount: ₹2,000. 

OPTION B: DECIDE LATER 

Suppose: 

Repair quotation: ₹2,000. 

Inspection fee: ₹500. 

Customer chooses Decide Later. 

Rules: 

Customer pays the inspection fee. 

Professional leaves. 

The original quotation remains valid for seven days. 

Customer can reconsider the quotation. 

If the customer accepts the same quotation within seven days: 

Professional returns. 

Professional performs the agreed repair. 

Customer receives a 50% credit against the previously paid inspection fee. 

Customer pays the adjusted repair amount. 

Calculation: 

Description 

Amount 

Original repair quotation 

₹2,000 

Inspection fee already paid 

₹500 

50% inspection fee credit 

₹250 

Final repair payment 

₹1,750 

Total customer expenditure: 

₹500 + ₹1,750 = ₹2,250. 

The inspection payment and inspection credit must be maintained separately. 

If the customer does not accept within seven days: 

Original quotation becomes Expired. 

The 50% inspection fee credit is no longer available. 

A new inspection or quotation process may be required. 

OPTION C: REJECT 

Customer rejects the quotation. 

Rules: 

Customer pays the inspection fee. 

Professional leaves. 

No repair booking proceeds through that quotation. 

The rejected quotation cannot be accepted again. 

13.3 Inspection Decision Table 

Customer Decision 

Inspection Fee 

Repair Payment 

Accept immediately 

No separate charge 

Full quotation 

Decide Later and accept within 7 days 

Already paid 

Quotation minus 50% inspection fee 

Decide Later and reject/allow expiry 

Paid 

No repair payment 

Reject 

Paid 

No repair payment 

13.4 Important Implementation Requirements 

Maintain separate financial information for: 

Original inspection fee. 

Inspection payment. 

Original repair quotation. 

Final agreed quotation after negotiation. 

Inspection credit. 

Final payable repair amount. 

Do not overwrite the original quotation. 

 

14. BOOKING AND APPOINTMENT SCHEDULING 

After customer acceptance, the appointment scheduling process begins. 

14.1 Professional Proposes Slots 

The professional must propose multiple available appointment slots. 

Example: 

18 December – 10:00 AM. 

18 December – 2:00 PM. 

19 December – 11:00 AM. 

14.2 Customer Selects Slot 

The customer receives the available slots. 

Rules: 

Customer must select exactly one slot. 

Customer cannot reject all slots and request alternatives in the MVP. 

Customer cannot reschedule after confirmation. 

14.3 Appointment Confirmation 

After customer selects a slot: 

Appointment becomes Confirmed. 

Date and time become final. 

Professional receives customer details. 

Booking moves to Confirmed status. 

The professional receives: 

Customer name. 

Customer mobile number. 

Service address. 

Requested service. 

Confirmed appointment. 

Agreed quotation. 

Customer details must only be shared after appointment confirmation. 

14.4 Cancellation After Appointment Confirmation 

In the MVP: 

Customer cannot cancel a confirmed appointment. 

Professional cannot cancel a confirmed appointment. 

No post-confirmation cancellation workflow is supported. 

No cancellation charges are implemented. 

Advanced cancellation management is excluded from the MVP. 

 

15. RESPONSE TIMEOUT AND CONNECTION CANCELLATION 

This mechanism applies to pending actions during the scheduling process. 

15.1 Timeout Rules 

When either party has a pending action: 

After one hour: 

Send a reminder notification. 

After three hours in total: 

Cancel the current booking connection. 

This applies to pending customer and professional scheduling actions. 

15.2 Example 

Professional proposes appointment slots. 

Customer does not select a slot. 

After one hour: 

Reminder is sent. 

After three hours: 

Current booking connection is cancelled. 

15.3 After Cancellation 

Only the current professional connection is cancelled. 

Original service request remains active, subject to its validity. 

Other eligible quotations remain available. 

Cancelled connection remains in history. 

Both parties receive notifications. 

15.4 Entity Separation 

The system must distinguish: 

Service Request. 

Quotation. 

Booking Connection. 

Appointment. 

These must not be represented through one overloaded status field. 

15.5 Important Restriction 

The timeout cancellation process applies before appointment confirmation. 

Once an appointment is confirmed, the MVP does not support cancellation. 

 

16. CHAT AND REAL-TIME COMMUNICATION 

ServiceHub will use ASP.NET Core SignalR. 

16.1 Chat Creation 

Once an appointment is confirmed: 

A chat conversation is automatically created. 

Customer and selected professional can communicate. 

Every confirmed booking gets an independent chat. 

Example: 

Customer A + Professional X + Plumbing Booking = Chat 1. 

Customer A + Professional X + Electrical Booking = Chat 2. 

Customer A + Professional Y + Plumbing Booking = Chat 3. 

Conversations must remain independent. 

16.2 Booking Details Card 

Display a structured booking information card inside the chat. 

Include: 

Customer name. 

Customer mobile number. 

Service location. 

Service category. 

Confirmed appointment. 

Agreed quotation. 

Booking status. 

Customer details must not be sent as ordinary text messages. 

16.3 Chat Features 

Implement: 

Real-time messaging. 

Message timestamps. 

Message persistence in SQL Server. 

Conversation history. 

Sender identification. 

Booking-based authorization. 

New-message notifications. 

Read receipts and delivery indicators may be considered. 

16.4 Chat Availability 

When a booking is completed or its booking connection is cancelled: 

Customer can view existing messages. 

Professional can view existing messages. 

Both parties can access history. 

Neither party can send new messages. 

Existing messages must not be deleted. 

Completed and cancelled conversations become read-only. 

16.5 Security 

Only the customer and professional associated with a booking can access its chat. 

 

17. NOTIFICATION SYSTEM 

ServiceHub requires persistent in-app notifications and real-time notification delivery. 

17.1 Customer Notifications 

Generate notifications for: 

New quotation received. 

Quotation accepted. 

Quotation rejected. 

Inspection fee information. 

Inspection quotation submitted. 

Appointment slots received. 

One-hour reminder. 

Booking connection cancellation. 

Appointment confirmation. 

New chat messages. 

Professional marks work completed. 

Payment confirmation. 

Booking status updates. 

No quotations received. 

17.2 Professional Notifications 

Generate notifications for: 

New service request. 

Customer accepts quotation. 

Customer rejects quotation. 

Customer submits counteroffer. 

Customer accepts counteroffer. 

Customer selects appointment slot. 

One-hour reminder. 

Booking connection cancellation. 

Appointment confirmation. 

New chat messages. 

Customer confirms work completion. 

Cash payment confirmation. 

Customer feedback. 

17.3 Implementation 

Notifications should support: 

Persistent in-app notifications. 

Real-time SignalR delivery. 

Optional email integration. 

Notification logic should be reusable. 

Do not duplicate notification code inside every controller. 

 

18. WORK COMPLETION 

18.1 Professional Completion 

After completing the service, the professional clicks: 

Mark as Completed 

18.2 Customer Confirmation 

Customer receives a notification. 

Customer can: 

Review the work. 

Provide a star rating from 1 to 5. 

Add optional feedback. 

Attach an optional image. 

Confirm completion. 

18.3 Booking Completion 

After customer confirmation: 

Booking status changes to Completed. 

Work completion record is stored. 

Customer rating is saved. 

Feedback is saved. 

Optional images are saved. 

Payment process begins. 

18.4 MVP Limitations 

Do not introduce: 

Rework workflow. 

Dispute resolution. 

Complaint handling in the completion process. 

Automatic no-response completion confirmation. 

These require separate future decisions. 

 

19. PAYMENT MANAGEMENT 

19.1 MVP Payment Methods 

Payment Method 

Status 

Cash 

Enabled 

Online Payment 

Disabled / Coming Soon 

19.2 Cash Payment Workflow 

After customer confirms work completion: 

Display final payable amount. 

Display available payment methods. 

Customer selects Pay with Cash. 

Customer confirms that cash was paid directly to the professional. 

Payment status becomes Paid. 

Payment process is closed. 

ServiceHub does not collect customer cash. 

Customer confirmation is sufficient to mark the payment as paid. 

Do not require an additional professional cash-receipt confirmation. 

19.3 Inspection Credit 

If the customer previously paid an inspection fee and is eligible for a 50% credit, calculate the final payable amount accordingly. 

Example: 

Description 

Amount 

Original quotation 

₹2,000 

Inspection fee already paid 

₹500 

Inspection credit 

₹250 

Final repair payment 

₹1,750 

19.4 Payment Records 

Maintain: 

Booking ID. 

Customer ID. 

Professional ID. 

Original quotation. 

Final agreed quotation. 

Inspection fee. 

Inspection credit. 

Final payable amount. 

Payment method. 

Payment status. 

Payment confirmation timestamp. 

Financial records must not be deleted. 

 

20. SERVICEHUB COMMISSION MANAGEMENT 

20.1 Commission Rule 

ServiceHub charges a flat 10% commission on every completed service. 

The commission percentage does not vary by service category. 

20.2 Commission Calculation 

Example: 

Final payable service amount = ₹2,000. 

ServiceHub commission = 10%. 

Commission = ₹200. 

Professional net earnings = ₹1,800. 

The commission must be calculated using the final payable service amount after any applicable inspection credit. 

20.3 Cash-Based Commission Collection 

The customer pays the professional directly in cash. 

The professional owes ServiceHub its 10% commission. 

ServiceHub maintains this amount as outstanding commission. 

Professionals can settle the outstanding amount by paying ServiceHub in cash. 

20.4 Commission Example 

A professional completes three services. 

Service 

Customer Payment 

Commission 

Plumbing 

₹2,000 

₹200 

Electrical 

₹3,000 

₹300 

AC Repair 

₹5,000 

₹500 

Total 

₹10,000 

₹1,000 

Outstanding commission = ₹1,000. 

The professional pays ₹600 to ServiceHub. 

Updated balance: 

Description 

Amount 

Total commission generated 

₹1,000 

Commission paid 

₹600 

Outstanding commission 

₹400 

20.5 Commission Tracking 

Maintain: 

Commission generated. 

Commission paid. 

Commission outstanding. 

Commission payment date. 

Payment method. 

Professional reference. 

Related booking reference. 

Partial payments are allowed. 

Every commission settlement must be recorded. 

Admin must be able to monitor commission balances and settlement history. 

Automated collection and online settlement are Future Scope. 

 

21. TWO-WAY RATINGS AND REVIEWS 

ServiceHub supports customer and professional ratings. 

21.1 Customer Rates Professional 

After the professional completes the work: 

Customer can provide: 

Star rating from 1 to 5. 

Optional written feedback. 

Optional image. 

The customer submits the review while confirming completion. 

21.2 Professional Rates Customer 

After customer confirms cash payment: 

Professional can provide: 

Star rating from 1 to 5. 

Optional written feedback. 

21.3 Review Rules 

Ratings must be associated with bookings. 

Only the relevant customer can rate the professional. 

Only the relevant professional can rate the customer. 

Duplicate ratings for the same booking are not allowed. 

Ratings contribute to respective profile ratings. 

Reviews cannot be edited after submission in the MVP. 

Review editing is not supported currently. 

 

22. CUSTOMER DASHBOARD 

The customer dashboard should provide the following modules. 

22.1 Overview 

Display: 

Active service requests. 

Received quotations. 

Pending negotiations. 

Upcoming appointments. 

Active bookings. 

Completed bookings. 

Pending payments. 

Notifications. 

22.2 Service Requests 

Provide: 

Create request. 

View active requests. 

View request details. 

View quotations. 

Compare quotations. 

Accept quotations. 

Reject quotations. 

Decide later. 

Negotiate. 

View expired requests. 

View closed requests. 

View request history. 

22.3 Bookings 

Provide: 

Confirmed appointments. 

Booking details. 

Booking chat. 

Booking status. 

Completed bookings. 

22.4 Payments 

Provide: 

Final payable amount. 

Inspection credit. 

Cash payment confirmation. 

Payment history. 

22.5 Profile 

Provide: 

Personal information. 

Contact information. 

Saved locations. 

 

23. PROFESSIONAL DASHBOARD 

23.1 Overview 

Display: 

Incoming service requests. 

Submitted quotations. 

Pending negotiations. 

Upcoming appointments. 

Active bookings. 

Completed services. 

Earnings. 

Commission information. 

Notifications. 

23.2 Service Management 

Provide: 

Register services. 

Add inspection fees. 

Update service information. 

Activate/deactivate listings. 

23.3 Request Management 

Provide: 

Incoming requests. 

Request details. 

Submit quotations. 

View quotation history. 

Track accepted quotations. 

Manage negotiation. 

23.4 Booking Management 

Provide: 

Propose appointment slots. 

View confirmed appointments. 

Access customer details after confirmation. 

Access booking chats. 

Mark work as completed. 

23.5 Feedback 

Provide: 

View customer ratings. 

Submit customer ratings after payment confirmation. 

23.6 Earnings and Commission 

Provide: 

Completed services. 

Customer payment records. 

Commission generated. 

Commission payments made to ServiceHub. 

Outstanding commission. 

Net earnings. 

Commission settlement history. 

 

24. ADMIN DASHBOARD 

The admin dashboard provides platform-level visibility. 

24.1 Analytics 

Display: 

Total customers. 

Total professionals. 

Total service listings. 

Total service requests. 

Total quotations. 

Active bookings. 

Completed bookings. 

Payment records. 

Commission generated. 

Outstanding commission. 

24.2 Management Modules 

Admin should be able to access: 

Customer management. 

Professional management. 

Service category management. 

Service listing management. 

Request monitoring. 

Quotation monitoring. 

Booking monitoring. 

Payment monitoring. 

Commission monitoring. 

Ratings and reviews. 

Complaint and dispute management can be introduced in a future phase. 

 

25. DATABASE REQUIREMENTS 

Database design must be completed before implementing EF Core entities. 

The following are candidate entities. 

These are logical business entities, not final table names. 

25.1 Identity 

ApplicationUser. 

CustomerProfile. 

ProfessionalProfile. 

Role. 

25.2 Services 

ServiceCategory. 

ProfessionalService. 

25.3 Location 

ServiceLocation. 

ProfessionalLocation or equivalent location information. 

25.4 Requests 

ServiceRequest. 

ServiceRequestImage. 

RequestRecipient or equivalent broadcast tracking. 

25.5 Quotations 

Quotation. 

QuotationHistory. 

NegotiationOffer or equivalent negotiation records. 

InspectionRecord. 

InspectionPayment. 

InspectionCredit. 

25.6 Bookings 

Booking. 

AppointmentSlot. 

Appointment. 

BookingStatusHistory. 

25.7 Communication 

ChatConversation. 

ChatParticipant, if required. 

ChatMessage. 

25.8 Notifications 

Notification. 

NotificationPreference, if required. 

25.9 Completion and Feedback 

WorkCompletion. 

CustomerReview. 

ProfessionalReview. 

ReviewImage. 

25.10 Financial Records 

Payment. 

CommissionRecord. 

CommissionPayment or equivalent settlement records. 

25.11 Administration 

AuditLog. 

Complaint or Report, if introduced later. 

25.12 Important Relationships 

The database must support: 

One customer creating multiple requests. 

One request receiving multiple quotations. 

One professional offering multiple services. 

One service category having multiple professional listings. 

One request receiving quotations from multiple professionals. 

One request having at most one active booking connection. 

One confirmed booking having one appointment. 

One confirmed booking having one chat. 

One booking having associated payment records. 

One booking having associated commission records. 

One completed booking having customer and professional reviews. 

One professional having multiple commission records and settlements. 

25.13 Database Constraints 

Pay special attention to: 

Unique constraints. 

Foreign keys. 

Indexes. 

Transactions. 

Concurrency. 

Status transitions. 

Financial consistency. 

Duplicate prevention. 

Referential integrity. 

Business rules must be enforced by the backend and database where appropriate, not only by the frontend. 

 

26. BACKEND DEVELOPMENT REQUIREMENTS 

Backend technology: ASP.NET Core Web API. 

Use: 

Controllers. 

DTOs. 

Business services. 

Domain entities. 

EF Core. 

Dependency injection. 

Async/await. 

Validation. 

Logging. 

Exception handling. 

Swagger/OpenAPI. 

Authentication. 

Authorization policies. 

Repositories should be introduced only where they provide meaningful value. 

Do not: 

Put all business logic inside controllers. 

Expose EF Core entities directly through API responses. 

Introduce unnecessary abstractions. 

Create complicated design patterns without justification. 

All important business operations must be testable independently. 

 

27. FRONTEND DEVELOPMENT REQUIREMENTS 

Frontend technology: 

React. 

TypeScript. 

Material UI. 

The frontend must provide: 

Reusable components. 

Shared layouts. 

Role-based dashboards. 

Protected routes. 

Centralised authentication handling. 

API service layer. 

Form validation. 

Loading states. 

Error states. 

Notification components. 

Responsive design. 

Reusable tables and cards. 

Suggested structure: 

src/ 
│ 
├── app/ 
├── components/ 
├── layouts/ 
├── features/ 
│   ├── auth/ 
│   ├── customer/ 
│   ├── professional/ 
│   ├── services/ 
│   ├── requests/ 
│   ├── quotations/ 
│   ├── negotiations/ 
│   ├── bookings/ 
│   ├── chat/ 
│   ├── payments/ 
│   ├── reviews/ 
│   └── admin/ 
│ 
├── hooks/ 
├── services/ 
├── types/ 
├── utils/ 
└── routes/ 

This is a proposed organisation and will be finalised during architecture design. 

Do not place all frontend logic inside App.tsx. 

 

28. SECURITY AND DATA PROTECTION 

Security is a fundamental requirement. 

Implement: 

Secure password hashing. 

JWT authentication. 

Refresh-token security. 

Role-based authorization. 

Resource-level authorization. 

Booking-based chat authorization. 

Secure image uploads. 

Input validation. 

Protection against IDOR vulnerabilities. 

Secure handling of customer mobile numbers. 

Secure handling of customer addresses. 

Appropriate CORS configuration. 

Environment-based secrets. 

Audit logging. 

Customer details must not be exposed to professionals before appointment confirmation. 

Customers and professionals must only access their authorised resources. 

 

29. NON-FUNCTIONAL REQUIREMENTS 

29.1 Performance 

API responses should be efficient. 

Listing endpoints should support pagination. 

Filtering and sorting should be supported. 

Database queries should be optimised. 

Real-time communication should be responsive. 

29.2 Security 

All private resources must require authorization. 

Passwords must never be stored in plain text. 

Sensitive information must be protected. 

API access must be secured. 

29.3 Reliability 

Booking creation must prevent duplicate active connections. 

Financial calculations must be consistent. 

Notifications must not reverse successful business transactions. 

Important operations must be transactional where necessary. 

29.4 Maintainability 

Clear layer separation. 

Reusable business logic. 

Consistent naming conventions. 

Modular organisation. 

Appropriate documentation. 

29.5 Scalability 

The system should be designed to support increasing customers, professionals, requests, quotations and messages without unnecessarily introducing microservices. 

29.6 Usability 

Simple customer workflows. 

Clear professional dashboard. 

Easy quotation comparison. 

Transparent financial information. 

Responsive UI. 

29.7 Auditability 

Important administrative and financial operations must be traceable. 

 

30. AUDIT LOGGING REQUIREMENTS 

Maintain audit logs for important administrative and financial operations. 

Every applicable audit record should contain: 

User ID. 

Action performed. 

Affected entity. 

Affected record ID. 

Timestamp. 

Previous value, where applicable. 

New value, where applicable. 

Examples: 

Admin deactivates a professional. 

Admin modifies a service category. 

Admin changes platform information. 

Commission settlement is recorded. 

Important financial records are updated. 

Audit records must not be editable by ordinary users. 

 

31. TESTING REQUIREMENTS 

Testing must be included throughout development. 

31.1 Backend Testing 

Use appropriate automated testing tools, including xUnit where applicable. 

Test: 

Business services. 

API endpoints. 

Authentication. 

Authorization. 

EF Core operations. 

Request broadcasting. 

Quotation management. 

Negotiation. 

Inspection calculations. 

Scheduling. 

Timeout processing. 

Chat authorization. 

Commission calculation. 

Cash payment confirmation. 

31.2 Frontend Testing 

Test: 

Authentication pages. 

Form validation. 

Role-based navigation. 

Dashboard components. 

Quotation comparison. 

Negotiation interactions. 

Booking workflows. 

Chat interfaces. 

Payment interfaces. 

31.3 Critical Business Scenarios 

The following scenarios must be tested: 

Multiple professionals receive the same request. 

Multiple quotations are submitted for one request. 

Customer rejects one quotation while keeping others available. 

Customer postpones a quotation decision. 

Customer accepts a quotation. 

Only one active booking connection is created. 

Customer and professional negotiate. 

Final negotiated amount remains immutable. 

Immediate inspection quotation acceptance charges no separate inspection fee. 

Decide Later collects the inspection fee. 

Eligible 50% inspection credit is calculated correctly. 

Inspection quotation expires after seven days. 

Rejected quotation cannot be accepted again. 

Scheduling reminder occurs after one hour. 

Connection is cancelled after three hours without response. 

Original request remains active after connection cancellation, subject to expiry. 

Customer selects one appointment slot. 

Customer details are shared only after confirmation. 

Each confirmed booking has an independent chat. 

Completed and cancelled chats become read-only. 

Customer confirms work completion. 

Cash payment is recorded. 

Commission is calculated at 10%. 

Professional settles commission in cash. 

Outstanding commission is calculated correctly. 

Customer submits a review. 

Professional submits a review after payment. 

Duplicate reviews are prevented. 

Important administrative operations generate audit logs. 

 

32. MVP AND FUTURE SCOPE SUMMARY 

32.1 MVP 

The MVP must include all approved core marketplace functionality. 

Module 

MVP 

Authentication 

Yes 

Customer profiles 

Yes 

Professional profiles 

Yes 

Multiple professional services 

Yes 

Inspection fees 

Yes 

Basic location management 

Yes 

Professional discovery 

Yes 

Service requests 

Yes 

Multiple quotations 

Yes 

Quotation comparison 

Yes 

Accept / Reject / Decide Later 

Yes 

Negotiation 

Yes 

Inspection workflow 

Yes 

Appointment scheduling 

Yes 

Scheduling timeout 

Yes 

Booking confirmation 

Yes 

SignalR chat 

Yes 

In-app notifications 

Yes 

Work completion 

Yes 

Cash payments 

Yes 

Commission tracking 

Yes 

Cash commission settlement 

Yes 

Two-way reviews 

Yes 

Admin dashboard 

Yes 

Audit logging 

Yes 

32.2 Future Scope 

Feature 

Future Scope 

Advanced location-based broadcasting 

Yes 

Configurable request radius 

Yes 

Dynamic geographical broadcasting 

Yes 

Seven-day service guarantee 

Yes 

Revisit functionality 

Yes 

Online payments 

Yes 

Automated commission collection 

Yes 

Appointment rescheduling 

Yes 

Alternative appointment slots 

Yes 

Advanced cancellation management 

Yes 

Dispute management 

Yes 

Advanced professional KYC 

Yes 

Duplicate request detection 

Yes 

Advanced analytics 

Yes 

AI-assisted recommendations 

Yes 

Advanced routing 

Yes 

Review editing 

Requires future approval 

 

33. BUSINESS DECISION LOG 

The following decisions were discussed and confirmed during requirement analysis. 

ID 

Decision 

Final Outcome 

Classification 

BD-01 

Inspection fee adjustment 

50% inspection fee credit when the same quotation is accepted within seven days after Decide Later 

Confirmed 

BD-02 

Inspection fee collection 

Collected only for Decide Later or Reject; not separately collected for immediate acceptance 

Confirmed 

BD-03 

Quotation modification 

Submitted quotation cannot be modified; additional work is future scope 

Confirmed 

BD-04 

No quotation received 

Request remains active for seven days, customer is notified, then request closes 

Confirmed 

BD-05 

Advanced location broadcasting 

Advanced geographical request broadcasting deferred 

Future Scope 

BD-06 

Quotation expiry 

Valid until seven-day request expiry or service completion, whichever happens first 

Confirmed 

BD-07 

Accepted connection cancellation 

Accepted quotation becomes Cancelled, not Rejected; other quotations remain available 

Confirmed 

BD-08 

Negotiation 

Customer and professional can exchange counteroffers; final agreed amount is immutable 

Confirmed 

BD-09 

Appointment cancellation 

No cancellation after appointment confirmation in MVP 

Confirmed 

BD-10 

Seven-day service guarantee 

Revisit and guarantee functionality will be implemented in a future phase 

Future Scope 

BD-11 

Commission collection 

10% commission accumulates as professional's outstanding amount; professional pays ServiceHub in cash 

Confirmed 

BD-12 

Chat availability 

Completed and cancelled booking chats become read-only 

Confirmed 

BD-13 

Review editing 

Submitted reviews cannot be edited in MVP 

Confirmed 

BD-14 

Audit logging 

Important administrative and financial operations must be recorded 

Confirmed 

BD-15 

Multiple similar requests 

Customers can create multiple requests; no duplicate detection or blocking in MVP 

Confirmed 

 

34. PENDING BUSINESS AND TECHNICAL DECISIONS 

The following items must be resolved before the relevant implementation begins. 

These are not approved requirements and must not be silently converted into business rules. 

34.1 Request Management 

Exact MVP request broadcasting eligibility. 

Whether request broadcasting in MVP should be based on service category alone or another approved rule. 

What happens when a request expires while an accepted booking connection is still progressing. 

How to handle requests that receive very few quotations. 

34.2 Quotation and Negotiation 

Whether professionals can withdraw quotations before customer acceptance. 

Whether negotiation has a maximum number of counteroffers. 

Whether counteroffers have an independent expiry period. 

What happens when negotiation fails. 

How the inspection workflow interacts with negotiated quotations. 

How to handle a quotation accepted after the original request has expired. 

34.3 Inspection 

Whether a new inspection fee is required when an expired quotation is reconsidered. 

Exact treatment of the inspection fee if the professional cannot complete the service. 

How revised service scope should be handled in a future enhancement. 

34.4 Scheduling 

What happens if a professional proposes slots that are no longer available. 

Exact handling of timezone and appointment date storage. 

How to handle exceptional circumstances after appointment confirmation, given the MVP cancellation restriction. 

34.5 Payments and Commission 

How professionals will practically settle accumulated commission with ServiceHub. 

Whether commission settlement requires admin verification. 

Whether commission payments need a receipt or reference number. 

How financial corrections will be handled. 

34.6 Communication 

How long chat messages should be retained. 

How long uploaded images should be retained. 

Whether additional notification channels are required. 

34.7 Administration 

Which administrative actions require additional approval. 

Which records admins can modify. 

Whether complaints and reports should be introduced in a later phase. 

These decisions will be discussed individually when they become relevant. 

 

35. DEVELOPMENT ROADMAP 

ServiceHub will be developed in nine structured phases. 

PHASE 1 – REQUIREMENT ANALYSIS 

Activities: 

Understand the business objective. 

Identify user roles. 

Identify functional requirements. 

Identify non-functional requirements. 

Identify business modules. 

Define customer workflow. 

Define professional workflow. 

Define admin workflow. 

Identify dependencies. 

Identify risks. 

Maintain decision log. 

Define MVP and future scope. 

Deliverable: Software Requirements Specification. 

Status: Draft completed, pending review and approval. 

PHASE 2 – SYSTEM ARCHITECTURE 

Design: 

Overall architecture. 

Backend project structure. 

Frontend project structure. 

Layer responsibilities. 

Module boundaries. 

Dependency flow. 

Authentication architecture. 

SignalR architecture. 

Notification architecture. 

File upload architecture. 

Location architecture. 

Background processing architecture. 

Deliverable: System Architecture Document. 

No coding until architecture is reviewed. 

PHASE 3 – DATABASE DESIGN 

Design: 

Entities. 

Attributes. 

Primary keys. 

Foreign keys. 

Relationships. 

Cardinality. 

Constraints. 

Indexes. 

Status enums. 

Audit and history requirements. 

Transactional operations. 

Provide an ER diagram. 

Deliverable: Database Design Document. 

Do not immediately generate EF Core entities. 

PHASE 4 – API DESIGN 

Design API endpoints module by module. 

For every endpoint document: 

HTTP method. 

Route. 

Purpose. 

Authentication. 

Authorization. 

Request DTO. 

Response DTO. 

Validation. 

Possible errors. 

Deliverable: API Specification. 

PHASE 5 – DEVELOPMENT ENVIRONMENT AND PROJECT SETUP 

Activities: 

Verify installed SDKs. 

Create solution. 

Create backend projects. 

Configure references. 

Configure SQL Server. 

Configure EF Core. 

Configure dependency injection. 

Configure Swagger. 

Create React application. 

Configure Material UI. 

Configure API communication. 

Configure Git and GitHub. 

Explain every command. 

PHASE 6 – BACKEND IMPLEMENTATION 

Suggested implementation order: 

Authentication and authorization. 

Customer profile. 

Professional profile. 

Service categories. 

Professional service management. 

Location management. 

Service discovery. 

Service request management. 

Request broadcasting. 

Quotation management. 

Negotiation. 

Inspection workflow. 

Booking and scheduling. 

Timeout processing. 

SignalR chat. 

Notification system. 

Work completion. 

Reviews and ratings. 

Payment and commission. 

Admin functionality. 

Each module must be implemented, tested and reviewed independently. 

PHASE 7 – FRONTEND IMPLEMENTATION 

Suggested order: 

Authentication pages. 

Customer dashboard. 

Professional dashboard. 

Service management. 

Service discovery. 

Request creation. 

Quotation comparison. 

Negotiation interface. 

Inspection workflow. 

Appointment scheduling. 

Booking management. 

Chat. 

Notifications. 

Work completion. 

Payments. 

Reviews. 

Admin dashboard. 

Integrate frontend with backend APIs. 

PHASE 8 – INTEGRATION AND TESTING 

Test complete end-to-end workflows. 

Simulate actual customer and professional accounts. 

Verify: 

Request creation. 

Multiple professional responses. 

Multiple quotations. 

Negotiation. 

Inspection. 

Appointment selection. 

Booking confirmation. 

Chat. 

Service completion. 

Payment. 

Commission. 

Reviews. 

PHASE 9 – DEPLOYMENT 

Implement: 

Production configuration. 

Environment variables. 

Docker. 

Database deployment. 

Backend deployment. 

Frontend deployment. 

HTTPS. 

CORS. 

Logging. 

Monitoring. 

Database migrations. 

GitHub workflows. 

CI/CD where appropriate. 

Final objective: A functioning deployed ServiceHub application. 

 

36. DEVELOPMENT AND COLLABORATION GUIDELINES 

The project must be developed incrementally. 

The following rules apply throughout development: 

Do not rush into coding. 

Do not generate the entire application in one response. 

Explain concepts before using them. 

Explain why each technology is selected. 

Use practical examples from ServiceHub. 

Explain frontend-backend communication. 

Explain how data moves into SQL Server. 

Explain authentication and authorization. 

Follow consistent naming conventions. 

Avoid unnecessary abstractions. 

Do not introduce technologies merely because they are popular. 

Do not skip testing. 

Maintain documentation. 

Track completed and pending modules. 

Do not change confirmed business rules without approval. 

Ask focused questions when requirements are ambiguous. 

Do not implement proposed features without approval. 

Maintain a decision log. 

Verify each module before proceeding. 

Summarise completed work, lessons learned and next steps. 

The developer must explain the architecture and implementation sufficiently for the project owner to understand and defend the design during technical interviews. 

 

37. FIRST DEVELOPMENT MILESTONE 

Before starting development, complete the following activities: 

Review this SRS. 

Identify missing requirements. 

Identify conflicting requirements. 

Confirm the pending business decisions that affect architecture. 

Approve the final requirements. 

Freeze the initial MVP scope. 

After approval, proceed to: 

PHASE 2 – SYSTEM ARCHITECTURE. 

No application code or project scaffolding should be generated before the architecture is reviewed and approved. 

 

38. FINAL PROJECT OBJECTIVE 

Our goal is to build ServiceHub as a complete, maintainable and production-oriented full-stack service marketplace. 

The platform must provide: 

Transparent service quotations. 

Multiple professional responses. 

Independent quotation histories. 

Customer-professional negotiation. 

Structured inspection workflows. 

Reliable appointment scheduling. 

Booking-specific communication. 

Transparent financial tracking. 

Professional commission management. 

Two-way reputation management. 

Administrative monitoring. 

The implementation must follow sound software engineering principles. 

ServiceHub is not just an application-building exercise. It is a real-world product engineering project through which we will understand requirements analysis, architecture, database design, API development, frontend development, testing, deployment and maintenance. 

END OF SERVICEHUB SOFTWARE REQUIREMENTS SPECIFICATION 

 

 

 

Appendix A – Database and Workflow Clarifications 

Status: Proposed – Pending Approval 

Purpose: Supplement the existing Software Requirements Specification with additional database-related business rules and workflow clarifications. 

A.1 Appointment Statuses 

The Appointment entity shall maintain its own lifecycle independently of the BookingConnection lifecycle. 

The proposed appointment statuses are: 

Scheduled 

Confirmed 

InProgress 

Completed 

Cancelled 

NoShow 

These statuses apply exclusively to appointments. 

BookingConnection statuses shall be maintained separately because a booking connection and an appointment represent different stages of the service workflow. 

Proposed Appointment Transitions 

Current Status 

Possible Next Status 

Scheduled 

Confirmed, NoShow 

Confirmed 

InProgress, NoShow 

InProgress 

Completed 

Completed 

None 

Cancelled 

None 

NoShow 

None 

The transition rules, including when an appointment can be cancelled and who can perform the cancellation, require final approval. 

A.2 Inspection Record Limitation 

Each quotation can have zero or one associated inspection record. 

An inspection record is created only when an inspection takes place. 

Multiple inspection records for the same quotation are not supported in the MVP. 

Reinspection and revisit workflows are outside the MVP scope. 

A.3 Commission Calculation 

The ServiceHub commission rate is 10%. 

The proposed commission calculation is: 

Commission Amount = Final Agreed Service Amount × 10% 

Rules: 

Commission is calculated using the final agreed service amount. 

Inspection fees are excluded from the commission calculation. 

Inspection fee credits do not automatically reduce the commission calculation base. 

Commission records must preserve the calculation details for auditing. 

A.4 Commission Settlement Rules 

Partial commission settlements are not supported in the MVP. 

A commission obligation must be settled completely or remain outstanding. 

One settlement transaction may cover multiple outstanding commission obligations. 

Each settlement must have allocation records identifying the commission obligations it covers. 

A.5 Payment Corrections and Refunds 

The MVP supports manual handling of full refunds and payment reversals. 

Partial refunds are not supported. 

Automated refund processing is outside the MVP scope. 

Original payment records must remain preserved. 

Refunds and reversals must be recorded separately from the original payment. 

Administrative actions involving refunds and reversals must be auditable. 

A.6 Appointment and Booking Relationship 

Each BookingConnection can have only one Appointment. 

Rescheduling is not supported in the MVP. 

Creating multiple appointments for the same BookingConnection is not supported. 

Appointment lifecycle management must remain separate from BookingConnection lifecycle management. 

A.7 User Profile Model 

A single user account may have both: 

Customer Profile 

Professional Profile 

Both profiles shall be associated with the same user identity. 

The system must not require separate login accounts when a person uses both roles. 

A.8 Active Booking Constraint 

A ServiceRequest may have multiple historical BookingConnections. 

However: 

Only one active BookingConnection may exist for a ServiceRequest at a time. 

Other valid quotations must remain available when a booking connection is cancelled. 

A cancelled BookingConnection must not automatically cancel the entire ServiceRequest. 

The active booking restriction applies to BookingConnections, not Appointments. 

A.9 Background Processing 

The MVP shall use an ASP.NET Core BackgroundService with database-backed polling for scheduled background operations. 

The background processing mechanism shall support: 

Service request expiry. 

Quotation expiry. 

Booking action reminders. 

Booking action timeouts. 

Other time-dependent workflow operations. 

Processing must be restart-safe and idempotent to prevent duplicate execution. 

A.10 Scope Clarification 

The following remain outside the MVP scope: 

Partial commission settlements. 

Partial refunds. 

Automated refund processing. 

Appointment rescheduling. 

Multiple appointments per booking connection. 

Multiple inspections for the same quotation. 

Reinspection and revisit workflows. 

Automatic duplicate service request detection. 

 