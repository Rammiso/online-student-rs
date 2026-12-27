# Implementation Plan: Back end for the Online Student Registration System

Source documents: SRS (Deliverable 1), Logical Schema and Data Dictionary (Deliverable 2), Project Guideline (Dec 2026).

## Progress

| Task | Title | Status |
|---|---|---|
| 1 | Repository and environment bootstrap | Complete |
| 2 | Database creation: 17 tables, constraints, seed data | Complete |
| 3 | Authentication, roles and registrar accounts | Complete |
| 4 | Admin setup: departments, programs, required documents, intakes | Complete |
| 5 | Applicant profile and browsing open programs | Complete |
| 6 | Draft application, tracking number, "My applications" | Complete |
| 7 | Document upload | Complete |
| 8 | Workflow engine, status-change handler, notifications, email, submit | Complete |
| 9 | Registrar review queue and document verification | Complete |
| 10 | Registrar decisions and resubmission | Complete |
| 11 | Seat acceptance, enrollment, automatic waitlist promotion | Complete |
| 12 | Admission letter PDF | Complete |
| 13 | Reports and exports | Complete |
| 14 | Hardening, demo data, documentation, traceability sign-off | Complete |

## Problem statement

Build the back end for the Online Student Registration System. This is guideline timeline item 4, "Back end: database creation, authentication, API for core features", which has a 6-day window. The output is a working ASP.NET Core 8 Web API on SQL Server (Docker) that can be exercised end to end in Swagger.

The plan covers all 22 user stories (US-01 to US-22) and all 10 business rules (BR-01 to BR-10) from the SRS. The database follows Deliverable 2 exactly: 17 tables, relationships R1-R22, and fixed seed ids. The front end, Figma and the formal test pass are out of scope for this phase.

## Requirements (decisions)

| # | Decision |
|---|---|
| Scope | All 22 user stories, including the admission-letter PDF and report exports |
| Stack | .NET 8 LTS, EF Core 8 migrations, SQL Server 2022 in Docker |
| Structure | Single Web API project with layered folders (Controllers, Services, Data, Dtos, Events, Infrastructure) |
| Defaults accepted | BCrypt, JWT with role claims, in-process status-change handler (no MediatR), local file storage, QuestPDF, one shared report query, `ProblemDetails` errors, FluentValidation |
| Seed data | Official lookup values, plus all Ethiopian regions with a representative set of zones |
| Testing | Swagger demo for every task, a `.http` smoke script, and xUnit tests only for pure business-rule logic |

## Background (findings from the three documents)

- **Fixed ids.** Role ids: 1 Applicant, 2 Registrar Officer, 3 Administrator. Status ids: 1 Draft, 2 Submitted, 3 Under Review, 4 Returned for Correction, 5 Approved, 6 Rejected, 7 Waitlisted, 8 Enrolled, 9 Declined. Check constraints and the API both use these numbers.
- **Seeded transitions (BR-07).** Ten rows in `StatusTransition`: Draft to Submitted, Submitted to Under Review, Under Review to {Approved, Rejected, Waitlisted, Returned}, Returned to Submitted, Waitlisted to Approved, Approved to {Enrolled, Declined}.
- **Derived, never stored.** Seats used, seats left, open or closed, waitlist position, unread count, report figures and the admission letter.
- **Rule enforcement is split between the database and the API.** The database enforces `UX_Application_Active` (BR-01), `CK_History_Note` (BR-08), the unique constraints (BR-06) and the CHECK ranges. The API enforces the deadline (BR-02), the seat count in a transaction (BR-03), documents (BR-04), the lock after submission (BR-05), the transition table (BR-07), waitlist order (BR-09) and roles (BR-10).
- **Guideline quality bar.** RESTful routes with correct status codes; server-side validation and consistent error responses; endpoints visible in Swagger; constraints enforced in the database as well as the application; the data dictionary must match the real database; no secrets in the repository; a README with run instructions; meaningful commits from every member.
- **Gaps in the documents.**
  - The scope lists "PDF and CSV export", but US-22 covers only CSV. PDF report export is added as a small final step.
  - No story creates departments or document types, but programs need a department. Minimal admin department endpoints are added and document types are seeded.
  - The notification table has no row for the initial draft's history record (R21 is 0..1).

## Proposed solution

### Architecture

```mermaid
flowchart LR
  Client[Swagger UI / React later] -->|JWT| C[Controllers<br/>role checks, DTO validation]
  C --> S[Services<br/>business rules, transactions]
  S --> R[Rules<br/>pure functions: deadline, capacity,<br/>transitions, eligibility]
  S --> W[ApplicationWorkflowService<br/>only code that changes StatusId]
  W --> H[StatusChangedHandler<br/>history + notification, then email]
  S --> D[(AppDbContext to SQL Server<br/>17 tables, constraints, seed)]
  H --> D
  H --> E[IEmailSender<br/>SMTP / MailHog / log]
  S --> F[IFileStorage<br/>uploads/ folder]
  S --> P[PDF: QuestPDF<br/>letter + report]
```

### Project layout

```
online-srs/
  docker-compose.yml        # sqlserver:2022 + mailhog (optional)
  .env.example              # SA password, JWT key (real .env is gitignored)
  README.md  .gitignore  global.json  .config/dotnet-tools.json
  docs/                     # this plan, traceability.md, db-verify.sql
  http/smoke.http           # end-to-end Swagger-equivalent script
  src/OnlineSrs.Api/
    Controllers/  Services/  Rules/  Dtos/  Validators/  Events/
    Data/ (AppDbContext, Entities/, Configurations/, Migrations/, Seed/)
    Infrastructure/ (Security, Email, Files, Pdf, Errors)
  tests/OnlineSrs.Tests/    # xUnit, rule logic only
```

### Status workflow (BR-07)

```mermaid
stateDiagram-v2
  [*] --> Draft: US-05
  Draft --> Submitted: US-07
  Submitted --> UnderReview: US-13
  UnderReview --> Approved: US-15
  UnderReview --> Rejected: US-15 (reason)
  UnderReview --> Waitlisted: US-15
  UnderReview --> Returned: US-14 (note)
  Returned --> Submitted: US-09
  Waitlisted --> Approved: US-16 (system)
  Approved --> Enrolled: US-10
  Approved --> Declined: US-10
```

### Status-change event handling (US-11)

```mermaid
sequenceDiagram
  participant Svc as Service
  participant WF as WorkflowService
  participant H as StatusChangedHandler
  participant DB as SQL Server
  participant Mail as IEmailSender
  Svc->>WF: ChangeStatus(app, to, userId?, note)
  WF->>DB: read StatusTransition, refuse if not allowed (BR-07)
  WF->>H: ApplicationStatusChanged event
  H->>DB: insert History + Notification(Pending), update StatusId (one transaction)
  Svc->>DB: COMMIT
  Svc->>Mail: send after commit
  Mail-->>DB: EmailStatus = Sent, or Failed + EmailError (never rolls back)
```

### Error contract

Every error is `ProblemDetails` with an extra `code` field that carries the rule ID, for example `"code": "BR-02"`, so a demo can show which rule fired.

| Status | When |
|---|---|
| 400 | Input validation failed (field errors included) |
| 401 | Not authenticated, or login failed (generic message) |
| 403 | Wrong role |
| 404 | Not found, including another applicant's tracking number (US-08) |
| 409 | Conflicts with current state: duplicate email or national ID, second active application (BR-01), invalid transition (BR-07), locked application (BR-05), intake full (BR-03) |
| 422 | Domain rule failed: deadline (BR-02), missing or unverified documents (BR-04), grade below minimum, missing note or reason (BR-08), invalid file type or size |

### Endpoint map

All routes are prefixed `/api`. Role: **A** Applicant, **R** Registrar, **Adm** Administrator.

| Group | Endpoint | Role | Story |
|---|---|---|---|
| Health | `GET /health` | public | Guideline 2.3 |
| Auth | `POST /auth/register`, `POST /auth/login`, `GET /auth/me` (logout is the client discarding the token) | public / any | US-01, US-02 |
| Lookups | `GET /lookups/regions`, `/regions/{id}/zones`, `/document-types` | any authenticated | US-03, US-18 |
| Profile | `GET/PUT /applicant/profile` | A | US-03 |
| Browse | `GET /programs/open` | A | US-04 |
| Applications | `POST /applications`, `GET /applications`, `GET /applications/{id}`, `GET /applications/by-tracking/{no}` | A | US-05, US-08 |
| Documents | `PUT /applications/{id}/documents/{documentTypeId}` (multipart), `GET /applications/{id}/documents/{docId}/file` (owner or R) | A / A, R | US-06, US-13 |
| Submit | `POST /applications/{id}/submit` (also used for resubmission) | A | US-07, US-09 |
| Seat | `POST /applications/{id}/accept`, `/decline` | A | US-10 |
| Letter | `GET /applications/{id}/admission-letter` | A | US-17 |
| Notifications | `GET /notifications`, `GET /notifications/unread-count`, `POST /notifications/{id}/read` | A | US-11 |
| Registrar | `GET /registrar/applications` (filters, paging), `GET /registrar/applications/{id}`, `POST .../open-review`, `PUT .../documents/{docId}/verification`, `POST .../return`, `.../approve`, `.../reject`, `.../waitlist` | R | US-12 to US-15 |
| Admin setup | `/admin/departments`, `/admin/programs` (+ `PUT .../requirements`, activate/deactivate), `/admin/intakes` | Adm | US-18, US-19 |
| Admin users | `/admin/registrars` (create, list, activate/deactivate) | Adm | US-20 |
| Reports | `GET /admin/reports/applications?intakeId=`, `GET .../export?format=csv\|pdf` | Adm | US-21, US-22 |

### Assumptions and interpretations

Decisions made where the SRS is silent or ambiguous.

1. **US-13 "opening" an application.** The application detail `GET` has no side effects. Moving it to Under Review is the explicit `POST .../open-review`, which the UI calls when the registrar opens the item.
2. **Deadline is inclusive.** An intake is open while today (UTC) is on or before `ApplicationDeadline`, following the data dictionary's "last day for starting and submitting".
3. **Resubmission after a return.** No documents may still be `Not Valid` or missing. The deadline is skipped (BR-02). The grade check is repeated.
4. **Replacing a file** resets that document to `Pending`. It overwrites the row for that document type, as the dictionary says.
5. **Waitlisted to Approved** has no manual endpoint. Only automatic promotion uses it, when Approved to Declined releases a seat (US-16). The promotion records `ChangedBy = NULL`.
6. **Notifications are created for every status change except the initial draft record**, matching R21.
7. **File extensions.** `.jpeg` is normalised to `jpg` because the check constraint allows only pdf, jpg and png. Sizes are rounded up to whole KB (minimum 1). File content is checked by magic bytes, not just by name.
8. **Seat counting.** The service locks the Intake row (`UPDLOCK`) inside the approval transaction, then counts Approved and Enrolled applications (BR-03). No columns are added to the schema.
9. **Logging out** is the client discarding the JWT. The API stays stateless and offers no revocation list.
10. **Dev credentials.** Demo accounts (admin, registrar, applicant) are seeded only in Development, with passwords from configuration. The JWT key and the SA password come from `.env` or user-secrets, never from the repository.

### Traceability: business rules to enforcement

| Rule | Database | API (service / rule class) |
|---|---|---|
| BR-01 | `UX_Application_Active` filtered unique index (StatusId not 6 and not 9) | Pre-check returns a readable 409; the index is the backstop |
| BR-02 | `CK`: deadline before start date | `DeadlinePolicy` on start and submit; resubmission exempt |
| BR-03 | `CK`: capacity > 0 | `SeatCapacity` count under `UPDLOCK` in the approval transaction |
| BR-04 | `UQ(ApplicationId, DocumentTypeId)` | Submit checks all required types are uploaded. Approve checks all are Verified. |
| BR-05 | none | `EditableStatusPolicy`: only Draft and Returned allow changes |
| BR-06 | Unique Email, filtered unique NationalId, TrackingNumber, StudentId | Generators plus friendly duplicate messages |
| BR-07 | FKs plus `StatusTransition` | `WorkflowService` reads the table before every change |
| BR-08 | `CK_History_Note` | Validators reject missing notes and reasons with a 422 first |
| BR-09 | `WaitlistedAt` column | Promotion orders by `WaitlistedAt`, then `ApplicationId` |
| BR-10 | `Role` and `UserAccount.RoleId` | `[Authorize(Roles=...)]` on every action, with a test that no action is unprotected |

## Task breakdown

**Day plan:** Day 1: Tasks 1-2. Day 2: Tasks 3-4. Day 3: Tasks 5-7. Day 4: Tasks 8-9. Day 5: Tasks 10-11. Day 6: Tasks 12-14.

**If time runs short, cut in this order:** the PDF report export, then US-22 CSV (Low), then US-17 letter (Low), then US-21 reports (Medium). Do not cut High stories.

### Task 1: Repository and environment bootstrap

**Objective:** A runnable empty API with SQL Server and mail running in Docker.

**Guidance:**
- Create the solution, `OnlineSrs.Api` (.NET 8) and `OnlineSrs.Tests` (xUnit).
- Add `.gitignore` (excluding `.env`, `uploads/`, `bin/`, `obj/`) and `global.json` pinned to 8.x. Add a `dotnet-tools.json` with `dotnet-ef` 8.
- Write `docker-compose.yml` with SQL Server 2022 (health check and a named volume) and an optional MailHog service. Add `.env.example`.
- Wire Swashbuckle with a JWT "Authorize" button and XML comments. Add a global exception handler that returns `ProblemDetails` with `code`. Add CORS for the React dev origin (`http://localhost:5173`). Add `GET /api/health` that checks the DB connection.
- Save this plan as `docs/backend-implementation-plan.md` and create an empty `docs/traceability.md` that later tasks fill in.
- Write a README stub with the run steps.

**Tests:** A smoke test that the app builds. The health endpoint returns 200 with the database up.

**Demo:** `docker compose up -d`, then `dotnet run`. Swagger opens and `/api/health` reports "database: ok".

**Traces:** Guideline 2.3 (Swagger, README, no secrets in the repo).

**Implementation notes (Task 1, completed):**
- Controllers use explicit lowercase route literals such as `[Route("api/health")]`. The `[controller]` token produced `/api/Health` in Swagger. All later controllers follow the same convention.
- `GET /api/health` probes SQL Server through the `master` database, so it reports `database: ok` before the application database exists (created in Task 2).
- In Development the API loads the repository-root `.env` (environment variables take priority), so one file configures both Docker and the API.
- Tests use a fake database checker and need no Docker. The live check against the SQL Server container is part of the demo.
- The `docker compose` v2 plugin is required on the developer machine. The compose file was verified with the standalone Compose v2.29.7 binary.

### Task 2: Database creation: 17 tables, constraints, seed data

**Objective:** The full Deliverable 2 schema is created by an EF Core migration, with the fixed seed data.

**Guidance:**
- Entities and `IEntityTypeConfiguration` classes for all 17 tables, using the dictionary's types, nullability, defaults (`SYSUTCDATETIME()`) and names.
- **Keys.** `Role` and `ApplicationStatus` use non-identity tinyint ids. `ApplicantProfile.UserId` is both PK and FK. `ProgramRequirement` and `StatusTransition` have composite keys.
- **Indexes.**
  - Unique: `Role.RoleName`, `UserAccount.Email`, `Region.RegionName`, `Department.DepartmentName`, `Program.ProgramName`, `DocumentType.DocumentName`, `ApplicationStatus.StatusName`, `Application.TrackingNumber`, `Enrollment.StudentId`.
  - Filtered unique: `UserAccount.NationalId` (where not null).
  - Composite unique: `Zone(RegionId, ZoneName)`, `Intake(ProgramId, AcademicYear)`, `ApplicationDocument(ApplicationId, DocumentTypeId)`.
  - Unique one-to-one: `Notification.HistoryId` and `Enrollment.ApplicationId`.
  - Filtered unique: `UX_Application_Active` on `(ApplicantId, IntakeId)` where `StatusId NOT IN (6, 9)`.
- **Check constraints.**
  - `ApplicantProfile`: DateOfBirth <= today, Gender in (Male, Female), GraduationYear 2000-2100, Grade12Result 0-700.
  - `Program`: DurationYears 1-8, MinGrade12Result 0-700.
  - `Intake`: AcademicYear format `YYYY/YYYY`, deadline before StartDate, Capacity > 0.
  - `Application`: TrackingNumber starts with `APP-`.
  - `ApplicationDocument`: extension in (pdf, jpg, png), size 1-5120, VerificationStatus in (Pending, Verified, Not Valid).
  - `StatusTransition`: From <> To.
  - `ApplicationStatusHistory`: `CK_History_Note`.
  - `Notification`: EmailStatus in (Pending, Sent, Failed).
- **Foreign keys.** Set all to `NoAction` or `Restrict`. This avoids SQL Server "multiple cascade paths" errors on `UserAccount` and `ApplicationStatus`, which are each referenced several times.
- **Seed with `HasData`.** Roles, nine statuses (with `IsFinal`), ten transitions, four document types, regions, and a representative set of zones per region.
- Add Development-only auto-migrate on startup. For non-Development, document `dotnet ef database update` and commit a generated `docs/db/schema.sql`.
- Write `docs/db-verify.sql`. It tries each violation inside a rolled-back transaction: a second active application, a rejected-without-note history row, a duplicate national ID, and a deadline after the start date. Each should fail.

**Tests:** None in xUnit. The verify script is the check, plus a column-by-column comparison against the data dictionary. Any difference means fixing the code, or updating Deliverable 2 if the document is wrong.

**Demo:** `dotnet ef database update`, then show 17 tables and the seed rows in SQL, and run `db-verify.sql` to show every constraint refusing bad data.

**Traces:** Deliverable 2 sections 2-5, R1-R22, BR-01, BR-06, BR-07, BR-08.

**Implementation notes (Task 2, completed):**
- The entity for the `Program` table is `AcademicProgram`, so it cannot clash with the `Program` entry-point class.
- SQL Server does not allow `IN` or `NOT IN` in a filtered index. `UX_Application_Active` therefore uses `[StatusId] <> 6 AND [StatusId] <> 9`, which means the same as `NOT IN (6, 9)`.
- `CK_History_Note` tests `Note IS NOT NULL` explicitly. Without it a NULL note makes the check UNKNOWN, and SQL Server accepts UNKNOWN.
- `Region.RegionId` is not an identity column, because the dictionary does not mark it as one. Region and zone ids are fixed in `LocationSeed` and must not be reordered. The 14 regions and 68 zones are a representative list.
- `IsActive` (default 1) uses `HasSentinel(true)`, otherwise EF omits `false` on insert and the database default turns it into `true`.
- `Role.RoleName` also has a check constraint for the three allowed names, as the dictionary lists them as allowed values.
- Tests set `Database:AutoMigrate=false`, so they still need no SQL Server.
- The column-by-column comparison covered all 86 columns (names, types, nullability, identity) and 14 defaults. No difference from Deliverable 2.

### Task 3: Authentication, roles and registrar accounts

**Objective:** Register, log in, token-based access, role enforcement and administrator-managed registrar accounts.

**Guidance:**
- **Auth.**
  - `POST /auth/register` creates an Applicant and hashes the password with BCrypt. A validator requires a password of at least 8 characters. Duplicate email or national ID returns a 409 that names which value is used.
  - `POST /auth/login` returns a JWT (the claims include the role) plus the role and name. Wrong credentials and deactivated accounts both return the same generic 401.
  - `GET /auth/me`.
- **Wiring.** JWT bearer authentication reads the key and issuer from configuration (failing at startup if the key is missing or under 32 characters). Add a `CurrentUser` service to read claims. Add 401 and 403 `ProblemDetails` responses.
- **Registrar management.** `POST /admin/registrars`, `GET /admin/registrars`, and activate/deactivate. This gives a protected Administrator endpoint, so the role check can be demonstrated now.
- **Development seed.** A Development-only seeder creates an admin account whose password comes from configuration.
- Add `Rules/PasswordPolicy` and its xUnit tests.

**Tests:** xUnit for password length boundaries (7 fails, 8 passes) and email normalisation.

**Demo (Swagger):**
1. Register an applicant (US-01 AC1).
2. Register again with the same email (the 409 names the email), then with a different email and the same national ID (the 409 names the national ID).
3. Log in with a wrong password (generic message).
4. Log in with the applicant token and call an admin endpoint (403).
5. Log in as admin, create a registrar, deactivate it, and show its login refused.

**Traces:** US-01, US-02, US-20, BR-06, BR-10.

**Implementation notes (Task 3, completed):**
- Routes are `/api/auth/register|login|me` and `/api/admin/registrars` (activate and deactivate are `POST .../{id}/activate` and `.../deactivate`).
- All controller endpoints require a signed-in user through `MapControllers().RequireAuthorization()`. Public ones carry `[AllowAnonymous]`. A fallback policy was not used, because it turned unknown routes into 401 instead of 404.
- The token uses plain claim names (`sub`, `role`, `name`, `email`) and expires after `Jwt:ExpiryMinutes` (60). Startup fails if `Jwt:Key` is missing or shorter than 32 characters. `GET /auth/me` returns 401 for a deactivated account, but other endpoints accept an old token until it expires. Deactivation therefore takes full effect within one token lifetime.
- Emails are trimmed and lowercased before they are stored or compared. Login runs a BCrypt check even for an unknown email, so timing does not reveal which emails exist.
- `PasswordPolicy` also refuses passwords over 72 bytes, because BCrypt would silently ignore the rest.
- Registrar management only touches accounts with the Registrar Officer role (others return 404), so an administrator cannot lock out another administrator.
- The Development seeder creates the administrator from `Seed__AdminEmail` and `Seed__AdminPassword` in `.env`. Without a password, nothing is created.
- FluentValidation runs in a global action filter and returns the normal 400 `ProblemDetails` with field errors and `code`.

### Task 4: Admin setup: departments, programs, required documents, intakes

**Objective:** An administrator can fully configure what applicants will see.

**Guidance:**
- Add `ProgramService`, `IntakeService` and thin controllers.
- **Departments.** Minimal `GET/POST /admin/departments` (a supporting endpoint noted above).
- **Programs.** Create, update, list and activate/deactivate. A duplicate name returns a 409. `PUT /admin/programs/{id}/requirements` replaces the set of required `DocumentType` ids. Deactivating changes no existing applications.
- **Intakes.** Create, update and list. Validate the deadline before the start date and capacity above 0. On update, capacity must not drop below the Approved plus Enrolled count (the count is 0 until Task 10 adds Approved applications, but the guard is built now). One intake per program and academic year returns a 409.
- Add `Rules/IntakeAvailability` (open or closed from the deadline, seats left from capacity and used seats), used from Task 5 onward.
- Create the `Rules/IntakePolicy` tests.

**Tests:** xUnit for deadline versus start date, capacity bounds, the open or closed boundary (deadline day is open, the day after is closed), and seats-left arithmetic.

**Demo:** As admin, create a department, then a program with 3 required documents. A duplicate program name is refused. Create an intake with a deadline after its start date (refused). Create a valid one. Deactivate the program.

**Traces:** US-18, US-19, BR-02, BR-03, BR-04, section 2.5 derived data.

**Implementation notes (Task 4, completed):**
- Routes: `/api/admin/departments`, `/api/admin/programs` (`PUT {id}/requirements`, `POST {id}/activate|deactivate`) and `/api/admin/intakes`. Program, intake and department lists return the derived values (seats used, seats left, `isOpen`) computed from the Applications table.
- Intake create and update take `programId` only on create. A program cannot be moved to another program.
- Unknown department or program ids return 404. Unknown document type ids in `PUT requirements` return 422 with code BR-04.
- `Rules/IntakePolicy` and `Rules/IntakeAvailability` are the pure rules. Unit tests cover both.

### Task 5: Applicant profile and browsing open programs

**Objective:** An applicant saves a profile once and browses programs that are open for application.

**Guidance:**
- **Lookups.** `GET /lookups/regions`, `/regions/{id}/zones`, `/document-types`.
- **Profile.** `GET/PUT /applicant/profile` creates or updates the single `ApplicantProfile` row. It validates required fields, the DOB, Grade 12 result 0-700 and that the zone exists. It sets `UpdatedAt`.
- **Browse.** `GET /programs/open` returns, per intake: program name, duration, minimum Grade 12 result, required documents, deadline, seats left and an `isOpen` flag. Closed intakes are included with `isOpen: false` (US-04 AC2). Inactive programs are hidden.
- Reuse `IntakeAvailability` from Task 4.

**Tests:** xUnit for the profile validation ranges (Grade 12 result 0 and 700 pass; -0.01 and 700.01 fail).

**Demo:** Save a profile and re-open it. Save with an invalid Grade 12 result (field error). List programs: one open with seats left, one closed with Apply disabled.

**Traces:** US-03, US-04.

**Implementation notes (Task 5, completed):**
- `GET /api/applicant/profile` returns 404 until a profile is saved. `PUT` creates or replaces it and sets `UpdatedAt`. Gender is accepted in any letter case and stored as `Male` or `Female`. Grade 12 results have at most 2 decimals, because the column would round more.
- `GET /api/programs/open` lists every intake of an active program. Open ones come first, ordered by deadline.

### Task 6: Start a draft application, tracking number and "My applications"

**Objective:** An applicant starts an application and sees it with its timeline.

**Guidance:**
- `POST /applications {intakeId}` checks that the intake exists, its program is active, and the deadline has not passed. It runs a pre-check for an active application (409, code BR-01) and treats the filtered index as the backstop. It also requires that the profile exists (422 otherwise), because eligibility needs the grade.
- Create the application with status Draft, a generated tracking number, and the first history row (`FromStatusId = NULL`, `ToStatusId = 1`).
- `TrackingNumberGenerator` produces `APP-{year}-{5 digits}`. Retry on unique violation inside the transaction.
- `GET /applications` (the caller's own), `GET /applications/{id}` (status, documents, flagged documents, timeline), and `GET /applications/by-tracking/{no}`. Another applicant's item returns 404 (US-08 AC3).
- Add the ownership check in one place (`ApplicationAccess`).
- Rejected and Declined applications no longer block a new application for that intake.

**Tests:** xUnit for the tracking-number format and the active-application predicate.

**Demo:** Apply (a draft with tracking number appears). Apply again (409 BR-01). Apply to the closed intake (422 BR-02). Open another applicant's tracking number (404). Show the one-row timeline.

**Traces:** US-05, US-08, BR-01, BR-02, BR-06.

**Implementation notes (Task 6, completed):**
- Order of checks when starting: intake exists (404), program active (422 `PROGRAM_INACTIVE`), deadline (422 BR-02), active application (409 BR-01), profile (422 `PROFILE_REQUIRED`).
- The draft, its first history row and the retry on a repeated tracking number run in one transaction. No notification is created for the first record.
- `ApplicationAccess.Owned()` is the single place for the ownership rule. Reads of another applicant's application return 404 `No application was found.`
- `ApplicationDetail` already lists documents, flagged documents and required documents, so Task 7 only has to fill the documents.

### Task 7: Document upload

**Objective:** An applicant uploads, lists and replaces required documents on an editable application.

**Guidance:**
- `IFileStorage` writes to `uploads/{applicationId}/{guid}.{ext}`, a folder outside the web root. It never uses the client's file name for the path. The original name is kept in `OriginalFileName` only.
- `PUT /applications/{id}/documents/{documentTypeId}` (multipart). Order of checks:
  1. The application is owned by the caller.
  2. The status is Draft or Returned (`EditableStatusPolicy`, BR-05, 409).
  3. The document type is in the program's `ProgramRequirement`.
  4. The extension is pdf, jpg, jpeg or png, and the magic bytes match.
  5. The size is 5 MB or less, stored as `FileSizeKb` rounded up.
- A new file inserts a row. A replacement overwrites the row, resets `VerificationStatus` to Pending, clears the review fields and deletes the old file.
- `GET .../documents/{docId}/file` streams the file to its owner or to a Registrar, and nobody else.
- Set the request-size limit above 5 MB so the API, not the server, returns the friendly message.

**Tests:** xUnit for `FileUploadPolicy` (extension map, 5120 KB boundary, 0-byte file, magic-byte mismatch, double extension).

**Demo:** Upload a PDF (listed under its document name). Upload a `.exe` renamed to `.pdf` (refused). Upload a 6 MB file (refused). Replace a file (status back to Pending).

**Traces:** US-06, BR-04, BR-05.

**Implementation notes (Task 7, completed):**
- Files are saved under `Storage:UploadsPath` (default `uploads/` in the API folder, gitignored) as `{applicationId}/{guid}.{ext}`. The path check refuses anything outside that folder.
- Refusals use 422 with the codes `FILE_TYPE_INVALID`, `FILE_EMPTY` and `FILE_TOO_LARGE`. A file with an allowed name but the wrong content (for example a program renamed to `.pdf`) is `FILE_TYPE_INVALID`.
- The request limit is 20 MB, so a 6 MB file reaches the API and gets its own message.
- Registrars can download the files of any application that has left Draft. Administrators cannot.

### Task 8: Workflow engine, status-change handler, notifications, email and submit

**Objective:** The first real status transition, with the history, notification and email all produced together.

**Guidance:**
- **Workflow service.** `ApplicationWorkflowService.ChangeStatusAsync(application, toStatusId, changedByUserId?, note?)` is the only code that updates `StatusId`. It reads `StatusTransition` and refuses anything not listed (409, BR-07). It requires a note for Returned and Rejected (422, BR-08). It raises `ApplicationStatusChanged`.
- **Handler.** `StatusChangedHandler` inserts the history row and a `Notification` (`EmailStatus = Pending`) inside the caller's transaction. After the commit it asks `IEmailSender` to send the email.
- **Email.** The message goes to `UserAccount.Email` and states the tracking number and the new status. `SmtpEmailSender` (MailKit) is used with MailHog in Docker. A `LoggingEmailSender` is used when `Email:Provider=Log`. A send failure sets `Failed` and `EmailError` and never rolls back the status change (US-11 AC3).
- **Submit.** `POST /applications/{id}/submit` works on Draft or Returned. Draft submissions require the deadline to be open. Returned resubmissions skip the deadline. It requires every required document uploaded (422 listing the missing ones) and the profile's Grade 12 result at least the program minimum (422 showing the minimum). It sets `SubmittedAt` and locks the application. On resubmission, no document may remain `Not Valid`.
- **Notifications.** `GET /notifications`, `GET /notifications/unread-count`, and `POST /notifications/{id}/read`, scoped to the caller's applications.
- Add `Rules/TransitionRules`, `EligibilityPolicy`, `DeadlinePolicy` and their tests.

**Tests:** xUnit for every allowed and refused transition pair, final statuses, notes required for 4 and 6, eligibility boundary (equal to the minimum passes), and the deadline policy including the resubmission exemption.

**Demo:**
1. Submit with a missing document (the 422 lists it).
2. Upload the rest and submit (status Submitted).
3. Show the timeline entry, the bell count of 1, and the email in MailHog at `localhost:8025`.
4. Stop MailHog and submit another application. The status still changes and the notification shows `EmailStatus = Failed`.
5. Try uploading to the submitted application (409 BR-05).

**Traces:** US-07, US-11, BR-02, BR-04, BR-05, BR-07, BR-08.

**Implementation notes (Task 8, completed):**
- `ApplicationWorkflowService` is the only code that sets `StatusId`. It does not save. Each caller saves in its own transaction, then calls `SendPendingEmailsAsync`. History, notification and status are therefore committed together.
- Email: `Email:Provider` is `Log` by default. Set `Email__Provider=Smtp` in `.env` to send through MailHog (`localhost:1025`, web UI `localhost:8025`). The connection times out after 5 seconds. A failure sets `EmailStatus = Failed` and `EmailError`.
- The error body of a refused submit carries `missingDocuments` or `minGrade12Result`, so a client can show them without parsing the message.
- Notifications are created for every change except the first draft record.

### Task 9: Registrar review queue and document verification

**Objective:** A registrar finds submitted applications and checks their documents.

**Guidance:**
- `GET /registrar/applications` lists applications with status Submitted or Under Review, showing tracking number, applicant name, program and submission date. Filters: `programId`, `statusId` (Submitted or Under Review only) and a submission date range. Add paging and sort by `SubmittedAt`.
- `GET /registrar/applications/{id}` returns the profile, documents with verification state and the timeline.
- `POST .../open-review` moves Submitted to Under Review through the workflow service. It does nothing if already Under Review.
- `PUT .../documents/{docId}/verification {status: Verified | Not Valid, note}` records the status, the note, `VerifiedBy` and `VerifiedAt`. It works only while the application is Under Review. A Not Valid result requires a note.
- All routes are `[Authorize(Roles="Registrar Officer")]`.

**Demo:** Log in as the registrar. Filter the queue by program and date. Open an application (status becomes Under Review and the applicant gets a notification). Verify one document and mark another Not Valid with a note. An applicant token on the queue returns 403.

**Traces:** US-12, US-13, BR-10.

**Implementation notes (Task 9, completed):**
- The queue sorts by `SubmittedAt` ascending (oldest first). `newestFirst=true` reverses it. The date range includes both end days.
- `GET /registrar/applications/{id}` works for every application that has left Draft, so a registrar can also look at decided ones. It has no side effects. Opening is the explicit `open-review` call.
- Document checks outside Under Review return 409 `NOT_UNDER_REVIEW`. Not Valid without a note returns 422 `NOTE_REQUIRED`.

### Task 10: Registrar decisions: return, approve, reject, waitlist and resubmission

**Objective:** Every submitted application can receive a decision, and returned applications can be fixed and resubmitted.

**Guidance:**
- **Return** (Under Review to Returned). It requires at least one document marked Not Valid and a non-empty note (422). The applicant is notified.
- **Reject** (Under Review to Rejected). It requires a non-empty reason (422).
- **Approve** (Under Review to Approved). In one transaction it locks the Intake row with `UPDLOCK`, checks that every required document is Verified (422, BR-04), and counts Approved and Enrolled applications against `Capacity`. If the intake is full, it returns a 409 with code `BR-03` and a hint to waitlist (US-15 AC2). Otherwise it approves.
- **Waitlist** (Under Review to Waitlisted). It sets `WaitlistedAt` to now.
- **Applicant side.** `GET /applications/{id}` shows the registrar's note and the flagged documents (US-09 AC1). The applicant replaces the flagged files with the Task 7 endpoint and resubmits with the Task 8 endpoint, and the status becomes Submitted again with a timeline entry.

**Tests:** xUnit for `SeatCapacity.CanApprove` (below, at and over capacity) and for the return and reject note rules.

**Demo:**
1. Return an application with a flagged document and a note. The applicant sees both and replaces the file.
2. Resubmit (works, even for an intake whose deadline has passed).
3. Approve until the intake is full. The extra approval is refused with a waitlist offer, and a waitlist decision is saved.
4. Reject without a reason (422).

**Traces:** US-09, US-14, US-15, BR-03, BR-04, BR-08.

**Implementation notes (Task 10, completed):**
- Approve locks the Intake row with `UPDLOCK, ROWLOCK`, checks the documents, counts Approved and Enrolled applications and changes the status in one transaction. A full intake returns 409 `BR-03` with `suggestedAction: waitlist`.
- Return checks the note first (422 BR-08), then that at least one document is Not Valid (422 `FLAGGED_DOCUMENT_REQUIRED`).
- Waitlist sets `WaitlistedAt`. Automatic promotion is Task 11.

### Task 11: Seat acceptance, enrollment and automatic waitlist promotion

**Objective:** Applicants finish enrollment or free the seat, and freed seats are given to the right waitlisted person.

**Guidance:**
- **Accept** (`POST /applications/{id}/accept`, Approved to Enrolled). In the same transaction it creates an `Enrollment` with a generated unique `StudentId`. Accept and decline work only from Approved and only for the owner (US-10 AC3).
- **Decline** (`POST .../decline`, Approved to Declined). The seat is released. In the same transaction, the Intake row is locked and the waitlisted application with the earliest `WaitlistedAt` (ties broken by `ApplicationId`) moves Waitlisted to Approved with `ChangedBy = NULL`. A notification and email follow. With no waitlist, the seat just becomes available (US-16 AC2).
- `Rules/WaitlistOrder` picks the promotion candidate. `StudentIdGenerator` makes the ID.
- Final statuses (Enrolled, Declined) allow no further change.

**Tests:** xUnit for the waitlist order (earliest first, tie-break, empty list), student ID format, and the Approved-only guard.

**Demo:**
1. Fill an intake and waitlist two applicants.
2. One approved applicant declines. The earliest waitlisted applicant becomes Approved automatically, with a history row that has no user.
3. The newly approved applicant accepts, and a student ID appears.
4. Try to decline an Enrolled application (409).

**Traces:** US-10, US-16, BR-03, BR-06, BR-09.

**Implementation notes (Task 11, completed):**
- Decline locks the Intake row, changes the status, saves, and then promotes while a seat is free and someone is waiting. Promotion normally gives one seat to one applicant, but it also covers a capacity that was raised.
- Student IDs look like `STU-2027-004217` (`STU-`, year, 6 digits). The service checks that the number is unused. The unique index is the backstop.
- `ApplicationDetail` now has `studentId`, `canRespondToSeat` and `canDownloadAdmissionLetter`, so a client can hide the buttons (US-10 AC3, US-17 AC2).

### Task 12: Admission letter PDF

**Objective:** An admitted applicant downloads a PDF letter.

**Guidance:** `GET /applications/{id}/admission-letter` works for Approved or Enrolled applications only, for the owner. It returns `application/pdf` built with QuestPDF from `Application`, `ApplicantProfile`, `Program` and `Intake` (name, program, intake, tracking number, plus the student ID when enrolled). The PDF is generated on request and not stored. Any other status returns a 409. Set the QuestPDF Community license in code.

**Tests:** xUnit for the status guard.

**Demo:** Download the letter for an Approved and an Enrolled application (opens correctly). A Draft application returns 409.

**Traces:** US-17, Deliverable 2 section 2.5.

**Implementation notes (Task 12, completed):**
- QuestPDF 2024.12.3 with the Community license (set in code). The letter shows name, program, department, academic year, start date, tracking number, and the student ID after enrollment. It is built on request and not stored.
- Another status returns 409 `LETTER_NOT_AVAILABLE`. Another applicant's application returns 404.

### Task 13: Reports and exports

**Objective:** An administrator sees admission progress and exports it.

**Guidance:**
- A single `ReportService.GetApplicationReport(intakeId)` query returns, per program, the application count by status and seats used against capacity. An intake with no applications returns an explicit empty-state flag (US-21 AC3).
- `GET /admin/reports/applications?intakeId=` returns JSON.
- `GET .../export?format=csv` returns the same data as a file. The CSV writer escapes quotes and commas, and neutralises cells that start with `=`, `+`, `-` or `@` so spreadsheet formulas cannot run.
- `format=pdf` is a small addition, from the scope's "PDF and CSV export", built with the same QuestPDF setup. It has no user story, so it is the first item to drop.

**Tests:** xUnit for the CSV writer (escaping and formula neutralisation).

**Demo:** Open the report for the demo intake (counts match the earlier decisions, and seats used equals Approved plus Enrolled). Export the CSV and open it in a spreadsheet. Check an empty intake.

**Traces:** US-21, US-22.

**Implementation notes (Task 13, completed):**
- `intakeId` is optional. Without it the report lists every intake. With an unknown id it returns 404. The report has one row per intake (program and academic year), with all nine statuses listed, also those with 0.
- Empty state: `isEmpty: true` and a message when the chosen intake (or the whole system) has no applications.
- CSV starts with a UTF-8 byte order mark so Excel reads it correctly. Text cells that start with `=`, `+`, `-`, `@`, tab or carriage return get a leading apostrophe. Numbers are written as numbers.
- `format=pdf` is included and can be dropped without touching anything else.

### Task 14: Hardening, demo data, documentation and traceability sign-off

**Objective:** The API is demo-ready, documented and verified against the documents.

**Guidance:**
- **Role matrix test (BR-10).** A reflection test fails if any controller action lacks `[Authorize]` or an explicit `[AllowAnonymous]`.
- **Error consistency.** Check that every error path returns `ProblemDetails` with a `code`.
- **Swagger.** Add summaries that name the story and rule IDs, and example payloads.
- **Demo data.** A Development-only idempotent seeder adds departments, programs with requirements, intakes (one open, one closed, one nearly full), and one demo account per role.
- **Smoke script.** `http/smoke.http` walks the full lifecycle: register, profile, apply, upload, submit, review, approve, accept, letter, report.
- **README.** Prerequisites, `docker compose up`, `dotnet ef database update`, `dotnet run`, demo credentials, and how to run the tests.
- **Traceability.** Finish `docs/traceability.md` (story, endpoint, tables, test or demo step). Re-run the data-dictionary comparison and, if the real database differs from Deliverable 2, record the fix. The guideline requires them to match.
- **Cleanup.** Remove unused code, and check that no secrets are committed.

**Tests:** The role-matrix test, plus a full `dotnet test` run.

**Demo:** Run `smoke.http` start to finish on a fresh database (`docker compose down -v`, then up). All 22 stories can be shown in Swagger.

**Traces:** Guideline section 5 (quality expectations), BR-10, and all stories.

**Implementation notes (Task 14, completed):**
- `ErrorConsistencyTests` checks that framework-made errors (unknown route, 401, 403, 400, 405, 415) are `application/problem+json` with a `code`. It found that the class-level `[Produces("application/json")]` turned every controller error into plain JSON, so that attribute was removed from the controllers.
- Demo data: `DemoDataSeeder` runs in Development when `Seed__DemoPassword` is set. It adds two departments, three programs with required documents, four intakes (open, closed, nearly full with one seat left, and a large open one), a registrar, an applicant and a seat holder with an Approved application. Dates are relative to today. It can run again without duplicating anything.
- `http/smoke.http` runs the full life of one application in the order of the demo. The same steps were run through `curl` on a fresh database, and every response matched.
- `docs/db/compare_dictionary.py` repeats the column-by-column comparison with Deliverable 2: 17 tables, 86 columns, no differences. `docs/db-verify.sql` still passes 21 of 21.
- Cleanup: no secrets are committed (`.env` and `uploads/` are ignored, `.env.example` has placeholders). `ActiveApplication.IsActive` is used only by its unit test, because the same rule is in the database index. It stays as the written rule.
- Final verification on the merged `main` (a fresh clone of GitHub, built and tested): 319 of 319 tests pass. On a fresh database: `docs/db-verify.sql` 21 of 21, `compare_dictionary.py` no differences, Swagger UI opens, the Swagger document lists 50 operations and every request body has an example.
- Email through MailHog was checked: a full lifecycle sent 4 emails (Submitted, Under Review, Approved, Enrolled), all 4 notifications were `Sent`.
- Concurrency was checked: two registrars approving the last seat of an intake at the same moment gave one 200 and one 409 `BR-03`, and exactly 1 seat used.
- Known issue: NuGet reports advisories for MailKit and for packages it pulls in (MimeKit, `System.Net.Http`, `System.Text.RegularExpressions` and `System.Security.Cryptography.Pkcs`). The latest MailKit still carries the first one. Email is used only against a trusted mail server (MailHog in development), so it was left as is. Revisit before a real deployment.
