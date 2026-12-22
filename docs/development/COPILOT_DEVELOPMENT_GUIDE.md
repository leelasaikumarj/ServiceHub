# ServiceHub – Copilot Development Guide

**Version:** 1.0  
**Status:** Proposed – Development Preparation  
**Project:** ServiceHub MVP  
**Purpose:** Controlled, phase-wise development using GitHub Copilot

---

# 1. Objective

This document defines how GitHub Copilot should be used to develop ServiceHub.

The goal is to use Copilot efficiently while maintaining:

- Consistent architecture.
- Correct business logic.
- Maintainable code.
- Database integrity.
- Security.
- Proper testing.
- Clear documentation.

Copilot must not be instructed to build the entire application in one operation.

Development must happen in small, controlled phases.

# 2. Development Principles

Copilot must follow these rules throughout the project:

1. Inspect existing code before making changes.
2. Read the relevant documentation before implementing a feature.
3. Do not modify confirmed business rules without approval.
4. Do not invent missing business requirements.
5. Do not implement future phases prematurely.
6. Avoid unnecessary abstractions and dependencies.
7. Follow the agreed architecture.
8. Use asynchronous programming where appropriate.
9. Implement validation on the backend.
10. Include appropriate error handling.
11. Write tests for implemented functionality.
12. Explain important implementation decisions.
13. Do not overwrite existing files without inspecting them.
14. Do not introduce unrelated refactoring.
15. Maintain documentation when implementation changes a design decision.

# 3. Approved Technology Stack

| Layer | Technology |
|---|---|
| Frontend | React |
| Frontend language | TypeScript |
| Frontend tooling | Vite |
| UI framework | Material UI |
| Backend | ASP.NET Core Web API |
| Backend language | C# |
| ORM | Entity Framework Core |
| Database | Microsoft SQL Server |
| Authentication | ASP.NET Core Identity |
| Authorization | JWT and role-based authorization |
| Real-time communication | SignalR |
| Maps | Leaflet |
| Map data | OpenStreetMap |
| Geocoding | Photon |
| Backend tests | xUnit |
| Frontend tests | Vitest and React Testing Library |
| End-to-end tests | Playwright |
| Version control | Git |
| Containerization | Docker |

Use compatible supported versions. First inspect the installed SDK and runtime environment.

Do not assume that a particular .NET SDK version is installed.

# 4. Repository Structure

The proposed repository structure is:

```text
ServiceHub/
│
├── backend/
│   ├── ServiceHub.sln
│   │
│   ├── ServiceHub.API/
│   ├── ServiceHub.Application/
│   ├── ServiceHub.Domain/
│   └── ServiceHub.Infrastructure/
│
├── frontend/
│   └── servicehub-client/
│
├── tests/
│   ├── ServiceHub.UnitTests/
│   ├── ServiceHub.IntegrationTests/
│   └── ServiceHub.ArchitectureTests/
│
├── docs/
│
├── docker/
│
├── scripts/
│
├── .gitignore
├── .editorconfig
├── README.md
└── LICENSE
```

The project names and references must be finalized before scaffolding.

Use the four-project backend structure:

1. API
2. Application
3. Domain
4. Infrastructure

Do not create additional projects without explaining why they are necessary.

# 5. Backend Architecture Rules

## 5.1 ServiceHub.API

Responsibilities:

- API controllers.
- HTTP request and response handling.
- Authentication configuration.
- Authorization configuration.
- Dependency injection registration.
- Middleware.
- Swagger/OpenAPI.
- API versioning.
- Exception handling.

Controllers must remain thin.

They should delegate business operations to the Application layer.

## 5.2 ServiceHub.Application

Responsibilities:

- Application use cases.
- Business workflow orchestration.
- DTOs.
- Request validation.
- Application interfaces.
- Service interfaces.
- Transaction coordination.

Application services must not directly depend on API controllers.

## 5.3 ServiceHub.Domain

Responsibilities:

- Domain entities.
- Enums.
- Business invariants.
- Domain-level rules.
- Domain events, if required.

The Domain project must not depend on Infrastructure or API.

## 5.4 ServiceHub.Infrastructure

Responsibilities:

- EF Core DbContext.
- Database configurations.
- Repository implementations, if needed.
- ASP.NET Core Identity persistence.
- External service integrations.
- Background processing infrastructure.
- File storage implementations.

# 6. Frontend Architecture Rules

Use feature-based organization.

```text
src/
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
├── hooks/
├── context/
├── types/
├── utils/
└── theme/
```

Rules:

- Do not put all application code in App.tsx.
- Reuse common components.
- Keep API calls outside presentation components.
- Centralize authentication state.
- Implement protected routes.
- Implement role-based navigation.
- Keep frontend validation consistent with backend validation.
- Never rely on frontend authorization as the only security mechanism.

# 7. Development Phases

Development is divided into eight phases.

Copilot is initially responsible only for Phase 0 and Phase 1.

The remaining phases will be developed incrementally with guidance and code review.

## Phase 0 – Project Foundation

**Tool:** GitHub Copilot

### Backend

- Verify installed .NET SDK.
- Create backend solution.
- Create four backend projects.
- Configure project references.
- Configure EF Core.
- Configure SQL Server connection.
- Configure dependency injection.
- Configure Swagger.
- Configure global exception handling.
- Configure logging.
- Add health-check endpoint.
- Verify backend startup.

### Frontend

- Create React + TypeScript + Vite application.
- Configure Material UI.
- Configure React Router.
- Configure Axios.
- Create a basic application layout.
- Create placeholder customer, professional, and admin route groups.
- Configure frontend environment variables.

### Acceptance criteria

- Backend solution builds.
- Backend starts successfully.
- Swagger opens.
- Health endpoint works.
- SQL Server connectivity is verified.
- Frontend starts successfully.
- Frontend can reach a basic backend endpoint.
- No business modules are implemented.

## Phase 1 – Authentication and User Management

**Tool:** GitHub Copilot

### Backend

- Configure ASP.NET Core Identity.
- Implement customer registration.
- Implement professional registration.
- Implement login.
- Implement logout/session invalidation according to the approved token design.
- Implement JWT authentication.
- Implement refresh-token handling after its design is approved.
- Implement role-based authorization.
- Implement profile creation.
- Implement protected profile endpoints.
- Implement authentication validation.
- Add authentication unit and integration tests.

### Frontend

- Registration screen.
- Login screen.
- Authentication state.
- Protected routes.
- Role-based navigation.
- Logout.
- Basic profile screens.
- API error handling.

### Acceptance criteria

- Customers can register and log in.
- Professionals can register and log in.
- JWT-protected endpoints work.
- Unauthorized requests are rejected.
- Role-based access works.
- Users cannot modify another user's profile.
- Frontend protected routes work.
- Automated tests pass.

### Important restriction

The question of whether one account can have both Customer and Professional profiles must be resolved before implementing the final identity/profile model.

Do not invent this behavior.

## Phase 2 – Service Management

**Development approach:** Guided development.

Modules:

- Service categories.
- Professional service registration.
- Service descriptions.
- Inspection fee configuration.
- Professional service management.
- Category discovery.

## Phase 3 – Service Requests and Location

Modules:

- Customer location management.
- Map selection.
- Geocoding.
- Service request creation.
- Known-issue workflow.
- Inspection-needed workflow.
- Professional request discovery.
- Request lifecycle.
- Seven-day no-quotation closure.

## Phase 4 – Quotations and Inspection

Modules:

- Multiple quotations per request.
- Quotation comparison.
- Original quotation immutability.
- Inspection records.
- Inspection fee.
- Decide Later.
- Inspection credit.
- Quotation expiry.

## Phase 5 – Negotiation and Booking

Modules:

- Negotiation offers.
- Offer history.
- Mutual agreement.
- Final agreed amount.
- BookingConnection.
- One-active-booking enforcement.
- Appointment proposals.
- Appointment selection.
- Timeout processing.

## Phase 6 – Communication and Financial Operations

Modules:

- SignalR chat.
- Chat persistence.
- Notifications.
- Work completion.
- Cash payment records.
- Payment adjustments.
- Commission calculations.
- Cash commission settlements.
- Reviews and ratings.

## Phase 7 – Admin, Testing and Deployment

Modules:

- Admin dashboard.
- User management.
- Service category management.
- Booking monitoring.
- Payment management.
- Commission management.
- Audit logs.
- Regression testing.
- Security testing.
- Deployment preparation.

# 8. Copilot Credit-Saving Workflow

For every phase, follow this process.

### Step 1: Give Copilot the project context

Provide:

- Relevant documentation.
- Current phase.
- Approved architecture.
- Scope restrictions.

Do not paste every document into every prompt.

### Step 2: Ask Copilot to inspect first

Copilot must:

- Inspect existing files.
- Identify the current architecture.
- Identify missing components.
- Present a proposed implementation plan.
- List files it intends to create or modify.
- Identify risks and ambiguities.

It must not code at this stage.

### Step 3: Review the plan

Check whether:

- The correct layers are being used.
- Existing files will be preserved.
- The scope matches the phase.
- No future modules are being introduced.
- The business rules are respected.

### Step 4: Approve implementation

Give permission to implement only the approved scope.

### Step 5: Test

Copilot must run relevant:

- Build commands.
- Unit tests.
- Integration tests.
- Frontend checks.

### Step 6: Review

Inspect the changed files and verify the results.

### Step 7: Commit and freeze

Once accepted:

- Commit the changes.
- Update documentation.
- Record the completed phase.
- Do not reopen the phase unless a defect or approved change requires it.

# 9. Required Copilot Response Format

At the end of every phase, Copilot must provide:

1. Summary of changes.
2. Files created.
3. Files modified.
4. Architecture decisions.
5. Database changes.
6. Commands executed.
7. Build results.
8. Test results.
9. Known limitations.
10. Remaining work.
11. Suggested Git commit message.

# 10. Prohibited Actions

Copilot must not:

- Build the entire application at once.
- Implement future phases without approval.
- Change confirmed business rules.
- Invent missing business decisions.
- Add AI features to the MVP.
- Introduce microservices.
- Introduce unnecessary third-party packages.
- Add automatic online payment processing.
- Implement fixed MRP pricing.
- Implement duplicate-request detection.
- Implement revisit/service-guarantee functionality.
- Implement rescheduling in MVP.
- Modify financial records without preserving history.
- Bypass backend authorization.
- Generate large amounts of unexplained code.

# 11. Definition of Phase Completion

A phase is complete only when:

- Its scope is implemented.
- Its build succeeds.
- Its tests pass.
- Its acceptance criteria are met.
- Relevant security checks pass.
- Documentation is updated.
- Changes are committed.
- No unresolved critical defects remain.

# 12. Final Development Rule

ServiceHub must be developed incrementally.

Copilot is a coding assistant, not the authority on ServiceHub business requirements.

The approved documentation and business decisions remain the source of truth.

If Copilot identifies a conflict, it must stop and report it rather than silently choosing a solution.