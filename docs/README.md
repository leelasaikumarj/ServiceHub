# ServiceHub – Project Documentation

**Project:** ServiceHub  
**Document Type:** Documentation Index  
**Current Stage:** Business Analysis and Technical Design  
**Development Status:** Implementation Not Started

---

## 1. Project Overview

ServiceHub is a service marketplace that connects customers with service professionals.

Customers can create service requests, receive quotations from multiple professionals, compare offers, negotiate prices, and proceed with one professional at a time.

The platform supports two primary service-request workflows:

1. Customers who already know their problem and want quotations.
2. Customers who need professional inspection before receiving a quotation.

The MVP focuses on delivering a reliable service marketplace with customer management, professional management, service requests, quotations, negotiation, booking, communication, payments, and administration.

AI-powered features are not included in the MVP.

---

## 2. Technology Stack

| Component | Technology |
|---|---|
| Frontend | React |
| Frontend Language | TypeScript |
| Frontend Build Tool | Vite |
| UI Framework | Material UI |
| Backend | ASP.NET Core Web API |
| Backend Language | C# |
| Architecture | Modular Monolith |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity + JWT |
| Real-time Communication | SignalR |
| Maps | Leaflet + OpenStreetMap |
| Geocoding | Photon |
| Backend Testing | xUnit |
| Frontend Testing | Vitest + React Testing Library |
| End-to-End Testing | Playwright |

Refer to `architecture/SYSTEM_ARCHITECTURE.md` for detailed architectural decisions.

---

## 3. Documentation Directory

### 3.1 Business Documentation

Location: `docs/business/`

| Document | Purpose |
|---|---|
| BA_EXECUTION_PLAN.md | Business analysis activities, phases, decisions and execution plan. |
| SRS.md | Complete software requirements and functional/non-functional requirements. |
| ENTITY_STATUS_TRANSITION_MATRIX.md | Entity statuses, transitions and lifecycle rules. |
| BUSINESS_VALIDATION_RULES.md | Business validations, constraints and pending validation decisions. |

### 3.2 Architecture Documentation

Location: `docs/architecture/`

| Document | Purpose |
|---|---|
| SYSTEM_ARCHITECTURE.md | Overall system architecture, technology choices and component responsibilities. |
| ARCHITECTURE_DECISION_RECORDS.md | Records important architecture decisions and their rationale. |

### 3.3 Database Documentation

Location: `docs/database/`

| Document | Purpose |
|---|---|
| DATABASE_DESIGN.md | Database design, entities, relationships and constraints. |
| DATABASE_ERD_AND_DATA_DICTIONARY.md | Entity relationship diagram, table structures, fields and data types. |

### 3.4 API Documentation

Location: `docs/api/`

| Document | Purpose |
|---|---|
| API_SPECIFICATION.md | API endpoints, request/response formats and conventions. |
| API_WORKFLOW_SPECIFICATION.md | End-to-end backend business workflows. |
| API_AUTHORIZATION_MATRIX.md | Role permissions, resource ownership and access-control rules. |

### 3.5 UI/UX Documentation

Location: `docs/ui-ux/`

| Document | Purpose |
|---|---|
| UI_UX_FLOW_SPECIFICATION.md | User journeys, screens, navigation and interface workflows. |

### 3.6 Testing Documentation

Location: `docs/testing/`

| Document | Purpose |
|---|---|
| TESTING_STRATEGY_AND_ACCEPTANCE_CRITERIA.md | Testing approach, test scenarios and acceptance criteria. |

### 3.7 Development Documentation

Location: `docs/development/`

| Document | Purpose |
|---|---|
| COPILOT_DEVELOPMENT_GUIDE.md | Development standards, Copilot instructions and implementation phases. |
| DEVELOPMENT_ROADMAP.md | Overall development roadmap and implementation sequence. |
| PHASE_COMPLETION_TRACKER.md | Tracks the progress and completion of development phases. |

### 3.8 Review Documentation

Location: `docs/reviews/`

| Document | Purpose |
|---|---|
| FINAL_DOCUMENTATION_CONSISTENCY_REVIEW.md | Records documentation inconsistencies, implementation blockers and pending decisions. |

---

## 4. Important Business Principles

The following principles must be preserved during implementation.

1. Multiple professionals can submit quotations for the same service request.
2. Customers can evaluate multiple quotations but proceed with only one active professional-booking connection at a time.
3. Rejecting one quotation must not automatically reject other valid quotations.
4. A cancelled booking connection must not automatically cancel the entire service request.
5. Original quotations are immutable.
6. Negotiation is allowed until mutual agreement.
7. Inspection fee and inspection credit rules must be followed.
8. Customers pay professionals in cash in the MVP.
9. ServiceHub tracks a 10% professional commission; professionals settle it with ServiceHub in cash.
10. Commission information is restricted to administrators unless explicitly approved otherwise.
11. Chat history becomes read-only after booking completion or cancellation.
12. Reviews and ratings are immutable.
13. Important administrative and financial actions must be recorded in audit logs.
14. Duplicate or similar request detection is not included in the MVP.
15. AI features are not included in the MVP.

Refer to the SRS and relevant business documents for complete rules.

---

## 5. Decision Status Convention

Every important requirement or technical decision must have one of these statuses.

| Status | Meaning |
|---|---|
| Confirmed | Explicitly agreed and approved. |
| Proposed | Recommended but not yet approved. |
| Pending Approval | Requires a decision before implementation. |
| Implemented | Development completed and verified. |
| Deferred | Intentionally postponed to a later phase. |

Developers must not treat proposed or pending decisions as confirmed requirements.

---

## 6. Documentation Priority

When documents contain conflicting information, follow this process:

1. Check the latest explicitly confirmed business decisions.
2. Check the SRS for approved functional requirements.
3. Check the API Workflow Specification for approved workflow behaviour.
4. Check the Business Validation Rules and Entity Status Matrix.
5. Check the Database Design and ERD.
6. Check the API Specification and Authorization Matrix.
7. Check the System Architecture.
8. Check the UI/UX and Testing documents.

The documentation consistency review identifies known conflicts and implementation blockers.

Do not silently resolve conflicts by making assumptions. Report them and request approval.

A newer document does not automatically override an explicitly confirmed business decision.

---

## 7. Development Phases

Development must follow the approved phase-wise roadmap.

| Phase | Scope | Development Approach |
|---|---|---|
| Phase 0 | Project foundation and initial setup | GitHub Copilot |
| Phase 1 | Authentication and user management | GitHub Copilot |
| Phase 2 | Service categories and professional services | Guided development |
| Phase 3 | Service requests and location management | Guided development |
| Phase 4 | Quotations and inspection workflows | Guided development |
| Phase 5 | Negotiation, booking and appointments | Guided development |
| Phase 6 | Chat, notifications and financial operations | Guided development |
| Phase 7 | Administration, testing and deployment | Guided development |

Only Phase 0 and Phase 1 are initially assigned to Copilot.

Copilot must not automatically proceed to subsequent phases.

---

## 8. Instructions for GitHub Copilot

Before making any code changes:

1. Inspect the existing repository.
2. Read the relevant documentation.
3. Understand the current implementation phase.
4. Identify missing requirements and unresolved decisions.
5. Present an implementation plan.
6. Wait for approval before modifying files.

During implementation:

- Follow the approved architecture.
- Follow the database design and API specifications.
- Implement only the approved phase scope.
- Avoid unnecessary abstractions and microservices.
- Do not duplicate existing functionality.
- Do not invent business rules.
- Do not change confirmed requirements without approval.
- Add appropriate validation and automated tests.
- Preserve existing working code.

After implementation:

- Run builds and relevant tests.
- Report files created or modified.
- Report implementation decisions.
- Report unresolved issues.
- Confirm whether acceptance criteria are satisfied.
- Do not begin the next phase automatically.

---

## 9. Important Implementation Restrictions

The following must not be introduced without approval:

- AI functionality in the MVP.
- Automatic online payment collection.
- Automatic commission deductions.
- Duplicate-request detection.
- Service revisit or guarantee workflows.
- Additional-work quotation modifications.
- Unapproved cancellation or rescheduling workflows.
- Microservices architecture.
- Unnecessary external paid services.

---

ServiceHub must be developed incrementally.

Understand the requirements first, finalize important decisions, design the solution, implement one phase at a time, test it, and then proceed.

**Do not prioritize writing code over understanding the business workflows.**

The goal is to build a maintainable, secure and reliable product rather than simply generate code quickly.