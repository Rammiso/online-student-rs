# Traceability matrix

Maps every user story (US) and business rule (BR) of the SRS to the API endpoints, database tables,
tests and demo steps that implement it. Each task in
[backend-implementation-plan.md](backend-implementation-plan.md) fills in its rows when it is completed.
Task 14 does the final review.

Status values: Planned, Done.

## User stories

| Story | Priority | Task | Endpoints | Tables | Tests / demo | Status |
|---|---|---|---|---|---|---|
| US-01 | High | 3 | `POST /api/auth/register` | UserAccount, Role | `PasswordPolicyTests`, `AccountValidatorTests`, `AuthorizationTests`; Swagger demo steps 1-2 | Done |
| US-02 | High | 3 | `POST /api/auth/login`, `GET /api/auth/me` | UserAccount, Role | `JwtTests`, `AuthorizationTests`; Swagger demo steps 3-4 | Done |
| US-03 | High | 5 | `GET/PUT /api/applicant/profile`, `GET /api/lookups/regions`, `/regions/{id}/zones` | ApplicantProfile, Region, Zone | `ProfileValidatorTests`; demo: save and reopen, grade 701 refused with a field error | Done |
| US-04 | Medium | 5 | `GET /api/programs/open` | Program, Department, Intake, ProgramRequirement, DocumentType, Application | `IntakeAvailabilityTests`; demo: open intake with seats left, closed intake with `isOpen: false` | Done |
| US-05 | High | 6 | `POST /api/applications` | Application, ApplicationStatusHistory | `ApplicationRulesTests`; demo: draft with tracking number, 409 BR-01, 422 BR-02 | Done |
| US-06 | High | 7 | `PUT /api/applications/{id}/documents/{documentTypeId}`, `GET .../documents/{docId}/file` | ApplicationDocument, ProgramRequirement | `FileUploadPolicyTests`, `EditableStatusPolicyTests`; demo: upload, renamed .exe, 6 MB file, replace | Done |
| US-07 | High | 8 | `POST /api/applications/{id}/submit` | Application, ApplicationDocument, ProgramRequirement, ApplicantProfile, Program | `EligibilityPolicyTests`, `DeadlinePolicyTests`; demo: missing document list, grade below minimum, submit | Done |
| US-08 | High | 6 | `GET /api/applications`, `/{id}`, `/by-tracking/{no}` | Application, ApplicationStatus, ApplicationStatusHistory | Demo: another applicant's number and id return 404; one-entry timeline | Done |
| US-09 | High | 10 | `GET /api/applications/{id}` (note and flagged documents), document upload, `POST .../submit` | ApplicationDocument, ApplicationStatusHistory | `DeadlinePolicyTests`; demo: replace flagged file, resubmit after the deadline | Done |
| US-10 | Medium | 11 | `POST /api/applications/{id}/accept`, `/decline` | Application, Enrollment, ApplicationStatusHistory | `SeatResponsePolicyTests`, `StudentIdGeneratorTests`; demo: accept gives `STU-...`, decline an Enrolled application 409 BR-07, `canRespondToSeat` false outside Approved | Done |
| US-11 | Medium | 8 | `GET /api/notifications`, `/unread-count`, `POST /api/notifications/{id}/read` | Notification, ApplicationStatusHistory, UserAccount | Demo: bell count, mail in MailHog, `EmailStatus = Failed` when mail is down | Done |
| US-12 | High | 9 | `GET /api/registrar/applications` | Application, Intake, Program, ApplicationStatus, UserAccount | Demo: filters by program, status and date; paging | Done |
| US-13 | High | 9 | `GET /api/registrar/applications/{id}`, `POST .../open-review`, `PUT .../documents/{docId}/verification` | ApplicationDocument, ApplicationStatusHistory | Demo: open moves to Under Review, verify and Not Valid with note | Done |
| US-14 | High | 10 | `POST /api/registrar/applications/{id}/return` | ApplicationDocument, ApplicationStatusHistory, Notification | `TransitionRulesTests`; demo: return without note 422, with note and a flagged document OK | Done |
| US-15 | High | 10 | `POST .../approve`, `.../reject`, `.../waitlist` | Application, Intake, ApplicationStatusHistory | `SeatCapacityTests`; demo: approve until full, then 409 BR-03; reject without reason 422 | Done |
| US-16 | High | 11 | `POST /api/applications/{id}/decline` (promotion in the same transaction) | Application, Intake, ApplicationStatusHistory, Notification | `WaitlistOrderTests`; demo: the applicant waitlisted first is Approved with `ChangedBy = NULL` and gets a notification; with nobody waiting the seat is just free | Done |
| US-17 | Low | 12 | `GET /api/applications/{id}/admission-letter` | Application, ApplicantProfile, Program, Intake, Enrollment | `SeatResponsePolicyTests`, `PdfTests`; demo: PDF for Approved and Enrolled, 409 `LETTER_NOT_AVAILABLE` otherwise | Done |
| US-18 | High | 4 | `/api/admin/departments`, `/api/admin/programs` (+ `PUT .../requirements`, activate, deactivate) | Department, Program, ProgramRequirement, DocumentType | Demo: duplicate name 409, deactivated program refuses new applications (422). Submit lists missing documents (Task 8) | Done |
| US-19 | High | 4 | `/api/admin/intakes` (create, update, list, get) | Intake | `IntakePolicyTests`; demo: deadline after start 400, capacity below seats used 422 | Done |
| US-20 | Medium | 3 | `POST/GET /api/admin/registrars`, `POST .../{id}/activate`, `.../deactivate` | UserAccount, Role | Swagger demo step 5 | Done |
| US-21 | Medium | 13 | `GET /api/admin/reports/applications?intakeId=` | Application, Intake, Program, ApplicationStatus | `PdfTests`; demo: counts per status, seats used = Approved + Enrolled, `isEmpty` with a message for an intake without applications | Done |
| US-22 | Low | 13 | `GET /api/admin/reports/applications/export?format=csv\|pdf` | same as US-21 | `CsvWriterTests` (escaping, formula neutralisation), `PdfTests`; demo: CSV with the same figures | Done |

## Business rules

| Rule | Task | Database enforcement | API enforcement | Tests / demo | Status |
|---|---|---|---|---|---|
| BR-01 | 2, 6 | `UX_Application_Active` (verified in `docs/db-verify.sql`) | Pre-check in `ApplicationService.StartAsync` returns a 409 with code BR-01. A race is caught from the index | `db-verify.sql` case 1; `ApplicationRulesTests`; demo: second Apply, and Apply again after Rejected | Done |
| BR-02 | 6, 8 | `CK_Intake_Deadline` (deadline before start) | `DeadlinePolicy` on start and submit. Resubmission after a return is exempt | `IntakeAvailabilityTests`, `DeadlinePolicyTests`; demo: closed intake 422 BR-02 | Done |
| BR-03 | 10 | `CK_Intake_Capacity` | Approval counts seats under `UPDLOCK` in one transaction (`SeatCapacity`). Capacity cannot drop below seats used | `SeatCapacityTests`, `IntakePolicyTests`; demo: extra approval 409 BR-03 with a waitlist hint. Declined seats are re-offered in Task 11 (`SeatResponseService`) | Done |
| BR-04 | 7, 8, 10 | `UX_ApplicationDocument_Application_DocumentType` | Upload accepts only required types. Submit lists missing documents. Approve needs every required document Verified | Demo: submit 422 listing missing, approve 422 listing unverified | Done |
| BR-05 | 7, 8 | none | `EditableStatusPolicy`: upload and submit refused unless Draft or Returned (409 BR-05) | `EditableStatusPolicyTests`; demo: upload to a submitted application | Done |
| BR-06 | 2, 3 | Unique `UX_UserAccount_Email`, filtered `UX_UserAccount_NationalId`, `UX_Application_TrackingNumber`, `UX_Enrollment_StudentId` | Registration and registrar creation return a 409 that names the email or national ID. `TrackingNumberGenerator` and `StudentIdGenerator` make the numbers | `db-verify.sql` cases 3, 6, 7, 20; `ApplicationRulesTests`, `StudentIdGeneratorTests`; Swagger demo step 2 | Done |
| BR-07 | 8 | `StatusTransition` seeded with 10 rows, `CK_StatusTransition_Different`, FKs on history | `ApplicationWorkflowService` reads the table before every change (409 BR-07) | `TransitionRulesTests` (all 81 pairs, and the rules equal the seed), `db-verify.sql` cases 8, 9 | Done |
| BR-08 | 8, 10 | `CK_History_Note` | The workflow service refuses Returned and Rejected without a note (422 BR-08) before the database does | `TransitionRulesTests`, `db-verify.sql` cases 2, 5; demo: reject without reason | Done |
| BR-09 | 11 | `Application.WaitlistedAt` | `WaitlistOrder.PickNext`: earliest `WaitlistedAt`, then lowest `ApplicationId`. Runs in the decline transaction | `WaitlistOrderTests`; demo: the first waitlisted applicant is promoted | Done |
| BR-10 | 3, 14 | `Role`, `UserAccount.RoleId` | `RequireAuthorization()` on all controllers, `[Authorize(Roles = ...)]` per role. The role-matrix test fails if an action has no `[Authorize]` or `[AllowAnonymous]` | `AuthorizationTests` (403 for wrong role, every action states its rule) | Done |

## Project guideline checks (section 2.3 and 5)

| Requirement | Task | Evidence | Status |
|---|---|---|---|
| Swagger/OpenAPI documentation | 1 | `/swagger`, JWT Authorize button, XML comments (`SwaggerTests`) | Done |
| Consistent error responses | 1 | `ProblemDetails` with `code` and `traceId` (`GlobalExceptionHandlerTests`, `HealthEndpointTests`) | Done |
| CORS for the React front end | 1 | `Cors:AllowedOrigins` (`HealthEndpointTests`) | Done |
| No secrets in the repository | 1 | `.env` ignored, `.env.example` only, password read from settings (`DatabaseConnectionTests`) | Done |
| README with run instructions | 1 | `README.md` | Done |
| Data dictionary matches the real database | 2, 14 | `python3 docs/db/compare_dictionary.py`: 17 tables, 86 columns, no differences. `docs/db-verify.sql`: 21 of 21 cases pass | Done |
| Constraints enforced in the database and in the application | 2, 14 | `docs/db-verify.sql` (database) and the rule classes with their tests (application) | Done |
| RESTful routes and correct status codes | 14 | Endpoint map in the plan. 400, 401, 403, 404, 409 and 422 as described in the error contract | Done |
| Server-side validation and consistent errors | 14 | FluentValidation filter and `ErrorConsistencyTests` (404, 401, 403, 400, 405, 415 all return `application/problem+json` with `code`) | Done |
| Every endpoint visible in Swagger, with examples | 14 | `/swagger`, XML summaries naming stories and rules, example payloads (`ExampleSchemaFilter`) | Done |
| Role checks on the server (BR-10) | 14 | `AuthorizationTests`, including the role-matrix test | Done |
| README with run instructions and demo accounts | 14 | `README.md`, `http/smoke.http` | Done |
