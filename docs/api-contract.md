# API contract for the front end

Everything a front-end developer needs to call the back end. It is generated from the live Swagger document
(`/swagger/v1/swagger.json`, 50 operations) and checked against the running API.
When an endpoint changes, regenerate this file or read Swagger directly at <http://localhost:5080/swagger>.

## Basics

- Base URL: `http://localhost:5080/api` (development). Swagger UI: `http://localhost:5080/swagger`.
- JSON in and out. Field names are camelCase. Dates are `yyyy-MM-dd`, date-times are UTC ISO 8601 (`2027-01-31T09:30:00`).
- CORS allows `http://localhost:5173` (the React dev server). Add other origins under `Cors:AllowedOrigins`.
- File upload uses `multipart/form-data` with one field named `file`.

## Sign in

1. `POST /api/auth/login` with `{ "email": "...", "password": "..." }`.
2. The response has `token`, `expiresAtUtc`, `userId`, `fullName` and `role` (`Applicant`, `Registrar Officer` or `Administrator`).
3. Send `Authorization: Bearer <token>` on every other request. The token lasts 60 minutes. There is no refresh: log in again on a 401.
4. Show the pages of the user's `role`. The server checks the role again on every call: a wrong role gets **403**.
5. Logout is the client forgetting the token.

Demo accounts (Development, passwords come from `.env`): `admin@srs.local`, `registrar@srs.local`, `applicant@srs.local`, `seat.holder@srs.local`.

## Errors

Every error is `application/problem+json`:

```json
{
  "title": "Conflict with the current state.",
  "status": 409,
  "detail": "You already have an active application for this intake (APP-2027-00123).",
  "code": "BR-01",
  "traceId": "00-..."
}
```

Show `detail` to the user and branch on `code`. Validation errors (400) also have `errors`, an object with one array of messages per field
(for example `errors.Password[0]`). Some errors carry extra fields: `missingDocuments`, `flaggedDocuments`, `unverifiedDocuments`,
`minGrade12Result`, `suggestedAction`.

| Status | Meaning | Typical `code` |
|---|---|---|
| 400 | A field is missing or invalid | `VALIDATION_FAILED` |
| 401 | No token, a bad token, or wrong login | `UNAUTHENTICATED` |
| 403 | The role is not allowed | `FORBIDDEN` |
| 404 | Not found. Another applicant's application is also 404 | `NOT_FOUND` |
| 409 | Conflicts with the current state | `BR-01` (second active application), `BR-03` (intake full, use the waitlist), `BR-05` (application locked), `BR-06` (email or national ID used), `BR-07` (status move not allowed), `CONFLICT`, `NOT_UNDER_REVIEW`, `LETTER_NOT_AVAILABLE` |
| 422 | A business rule failed | `BR-02` (deadline), `BR-04` (documents), `BR-08` (note or reason needed), `ELIGIBILITY`, `PROFILE_REQUIRED`, `PROGRAM_INACTIVE`, `FILE_TYPE_INVALID`, `FILE_TOO_LARGE`, `FILE_EMPTY`, `NOTE_REQUIRED`, `FLAGGED_DOCUMENT_REQUIRED` |

## Application statuses

| Id | Name | Final | Applicant can |
|---|---|---|---|
| 1 | Draft | no | upload documents, submit |
| 2 | Submitted | no | wait (locked) |
| 3 | Under Review | no | wait (locked) |
| 4 | Returned for Correction | no | read the note, replace flagged documents, resubmit |
| 5 | Approved | no | accept or decline, download the admission letter |
| 6 | Rejected | yes | read the reason in the timeline |
| 7 | Waitlisted | no | wait. Promoted automatically when a seat is freed |
| 8 | Enrolled | yes | download the letter, see the student ID |
| 9 | Declined | yes | nothing |

`GET /api/applications/{id}` returns `canRespondToSeat` and `canDownloadAdmissionLetter`, so the UI can show or hide the buttons.
An intake is open while `isOpen` is true (deadline day included). Show Apply disabled when it is false.

## Endpoints

All paths start with `/api`. Replies to unlisted statuses follow the error table above.

### Public

| Method | Path | What it does | Request body | Success | Other responses |
|---|---|---|---|---|---|
| POST | `/api/auth/login` | Logs in and returns a token (US-02). | LoginRequest | 200 LoginResponse | 400, 401 |
| POST | `/api/auth/register` | Creates an applicant account (US-01). | RegisterRequest | 201 UserResponse | 400, 409 |
| GET | `/api/health` | Checks that the API is running and that SQL Server is reachable. |  | 200 HealthResponse | 503 |

### Any signed-in user

| Method | Path | What it does | Request body | Success | Other responses |
|---|---|---|---|---|---|
| GET | `/api/auth/me` | Returns the signed-in user. |  | 200 UserResponse | 401 |
| GET | `/api/lookups/document-types` | Lists the document types (US-06, US-18). |  | 200 DocumentTypeResponse[] |  |
| GET | `/api/lookups/regions` | Lists the regions (US-03). |  | 200 RegionResponse[] |  |
| GET | `/api/lookups/regions/{regionId}/zones` | Lists the zones of one region (US-03). |  | 200 ZoneResponse[] | 404 |

### Applicant

| Method | Path | What it does | Request body | Success | Other responses |
|---|---|---|---|---|---|
| GET | `/api/applicant/profile` | Returns the saved profile of the signed-in applicant (US-03). |  | 200 ProfileResponse | 404 |
| PUT | `/api/applicant/profile` | Creates or replaces the profile (US-03). Required: all fields. Grade 12 result is 0 to 700. | ProfileRequest | 200 ProfileResponse | 400 |
| POST | `/api/applications` | Starts a draft application for an intake (US-05). | StartApplicationRequest | 201 ApplicationDetail | 404, 409, 422 |
| GET | `/api/applications` | Lists the signed-in applicant's own applications, newest first (US-08). |  | 200 ApplicationSummary[] |  |
| GET | `/api/applications/by-tracking/{trackingNumber}` | Finds an application by tracking number (US-08). |  | 200 ApplicationDetail | 404 |
| GET | `/api/applications/{applicationId}` | Returns one application with its documents, flagged documents and timeline (US-08). |  | 200 ApplicationDetail | 404 |
| POST | `/api/applications/{applicationId}/accept` | Accepts an approved seat. The status becomes Enrolled and a student ID is generated (US-10). |  | 200 ApplicationDetail | 404, 409 |
| GET | `/api/applications/{applicationId}/admission-letter` | Downloads the admission letter as a PDF (US-17). Only for Approved and Enrolled applications. |  | 200 string | 404, 409 |
| POST | `/api/applications/{applicationId}/decline` | Declines an approved seat (US-10). The seat goes to the longest-waiting waitlisted applicant, if any (US-16, BR-09). |  | 200 ApplicationDetail | 404, 409 |
| PUT | `/api/applications/{applicationId}/documents/{documentTypeId}` | Uploads or replaces the file for one required document type (US-06). | multipart file | 201 ApplicationDocumentResponse | 404, 409, 422 |
| POST | `/api/applications/{applicationId}/submit` | Submits a draft, or resubmits a returned application (US-07, US-09). |  | 200 ApplicationDetail | 404, 409, 422 |
| GET | `/api/notifications` | Lists the applicant's notifications, newest first (US-11). |  | 200 NotificationResponse[] |  |
| GET | `/api/notifications/unread-count` | The number on the bell icon. |  | 200 UnreadCountResponse |  |
| POST | `/api/notifications/{notificationId}/read` | Marks one notification as read. |  | 200 NotificationResponse | 404 |
| GET | `/api/programs/open` | Lists intakes of active programs for browsing (US-04). |  | 200 OpenProgramResponse[] |  |

### Applicant (owner) or Registrar Officer

| Method | Path | What it does | Request body | Success | Other responses |
|---|---|---|---|---|---|
| GET | `/api/applications/{applicationId}/documents/{documentId}/file` | Downloads a stored file. Allowed for the applicant who owns it and for registrars (US-13). |  | 200 string | 404 |

### Registrar Officer

| Method | Path | What it does | Request body | Success | Other responses |
|---|---|---|---|---|---|
| GET | `/api/registrar/applications` | The review queue: Submitted and Under Review applications, oldest submission first (US-12). |  | 200 QueueItemPagedResult | 400 |
| GET | `/api/registrar/applications/{applicationId}` | Returns the application with the applicant's profile, documents and timeline (US-13). Has no side effects. |  | 200 RegistrarApplicationDetail | 404 |
| POST | `/api/registrar/applications/{applicationId}/approve` | Approves the application (US-15). Every required document must be Verified and a seat must be free. |  | 200 RegistrarApplicationDetail | 409, 422 |
| PUT | `/api/registrar/applications/{applicationId}/documents/{documentId}/verification` | Records the result of checking one document (US-13). Works only while the application is Under Review. | VerifyDocumentRequest | 200 ApplicationDocumentResponse | 409, 422 |
| POST | `/api/registrar/applications/{applicationId}/open-review` | Moves a Submitted application to Under Review. Does nothing if it is already Under Review (US-13). |  | 200 RegistrarApplicationDetail | 409 |
| POST | `/api/registrar/applications/{applicationId}/reject` | Rejects the application (US-15). A written reason is required. | RejectRequest | 200 RegistrarApplicationDetail | 422 |
| POST | `/api/registrar/applications/{applicationId}/return` | Returns the application for correction (US-14). Needs a note and at least one document marked Not Valid. | ReturnRequest | 200 RegistrarApplicationDetail | 409, 422 |
| POST | `/api/registrar/applications/{applicationId}/waitlist` | Puts the application on the waitlist (US-15). |  | 200 RegistrarApplicationDetail | 409 |

### Administrator

| Method | Path | What it does | Request body | Success | Other responses |
|---|---|---|---|---|---|
| GET | `/api/admin/departments` | Lists the departments. Administrator only. |  | 200 DepartmentResponse[] |  |
| POST | `/api/admin/departments` | Creates a department that can own programs (US-18). Administrator only. | DepartmentRequest | 201 DepartmentResponse | 400, 409 |
| GET | `/api/admin/intakes` | Lists intakes with seats used, seats left and whether they are open. Optional filter by program. |  | 200 IntakeResponse[] |  |
| POST | `/api/admin/intakes` | Creates an intake with capacity and deadline (US-19). | IntakeCreateRequest | 201 IntakeResponse | 400, 404, 409 |
| GET | `/api/admin/intakes/{intakeId}` | Returns one intake. |  | 200 IntakeResponse | 404 |
| PUT | `/api/admin/intakes/{intakeId}` | Updates an intake (US-19). | IntakeUpdateRequest | 200 IntakeResponse | 400, 404, 409, 422 |
| GET | `/api/admin/programs` | Lists all programs, active or not, with their required documents (US-18). |  | 200 ProgramResponse[] |  |
| POST | `/api/admin/programs` | Creates a program (US-18). Set its required documents afterwards with PUT .../requirements. | ProgramRequest | 201 ProgramResponse | 400, 404, 409 |
| GET | `/api/admin/programs/{programId}` | Returns one program. |  | 200 ProgramResponse | 404 |
| PUT | `/api/admin/programs/{programId}` | Updates the details of a program. | ProgramRequest | 200 ProgramResponse | 404, 409 |
| POST | `/api/admin/programs/{programId}/activate` | Makes the program available again. |  | 200 ProgramResponse | 404 |
| POST | `/api/admin/programs/{programId}/deactivate` | Stops new applications for the program. Existing applications are not changed (US-18). |  | 200 ProgramResponse | 404 |
| PUT | `/api/admin/programs/{programId}/requirements` | Replaces the set of documents that applicants must upload for this program (BR-04). | ProgramRequirementsRequest | 200 ProgramResponse | 404, 422 |
| POST | `/api/admin/registrars` | Creates a registrar officer account (US-20). Administrator only. | CreateRegistrarRequest | 201 RegistrarResponse | 400, 409, 403 |
| GET | `/api/admin/registrars` | Lists all registrar officer accounts. Administrator only. |  | 200 RegistrarResponse[] |  |
| POST | `/api/admin/registrars/{userId}/activate` | Reactivates a registrar account. Administrator only. |  | 200 RegistrarResponse | 404 |
| POST | `/api/admin/registrars/{userId}/deactivate` | Deactivates a registrar account, so its owner can no longer log in (US-20). Administrator only. |  | 200 RegistrarResponse | 404 |
| GET | `/api/admin/reports/applications` | Applications per program and status, and seats used against capacity (US-21). |  | 200 ApplicationReport | 404 |
| GET | `/api/admin/reports/applications/export` | Downloads the same report as a CSV or PDF file (US-22). |  | 200 string | 400, 404 |

## Request bodies (examples)

#### CreateRegistrarRequest

```json
{
  "fullName": "Hana Tesfaye",
  "email": "hana@srs.local",
  "password": "Reg1strar!"
}
```

#### DepartmentRequest

```json
{
  "departmentName": "Computing and Informatics"
}
```

#### IntakeCreateRequest

```json
{
  "programId": 1,
  "academicYear": "2027/2028",
  "startDate": "2027-09-01",
  "applicationDeadline": "2027-08-01",
  "capacity": 30
}
```

#### IntakeUpdateRequest

```json
{
  "academicYear": "2027/2028",
  "startDate": "2027-09-01",
  "applicationDeadline": "2027-08-01",
  "capacity": 40
}
```

#### LoginRequest

```json
{
  "email": "abebe@example.com",
  "password": "Str0ng-Pass"
}
```

#### ProfileRequest

```json
{
  "dateOfBirth": "2007-03-14",
  "gender": "Female",
  "phone": "+251911000000",
  "zoneId": 1,
  "previousSchool": "Bole Preparatory School",
  "graduationYear": 2025,
  "grade12Result": 540.5
}
```

#### ProgramRequest

```json
{
  "departmentId": 1,
  "programName": "BSc Software Engineering",
  "durationYears": 4,
  "minGrade12Result": 450
}
```

#### ProgramRequirementsRequest

```json
{
  "documentTypeIds": [
    1,
    3,
    4
  ]
}
```

#### RegisterRequest

```json
{
  "fullName": "Abebe Kebede",
  "email": "abebe@example.com",
  "nationalId": "ID-123456",
  "password": "Str0ng-Pass"
}
```

#### RejectRequest

```json
{
  "reason": "The Grade 12 certificate could not be confirmed."
}
```

#### ReturnRequest

```json
{
  "note": "Please upload a clearer copy of your ID."
}
```

#### StartApplicationRequest

```json
{
  "intakeId": 1
}
```

#### VerifyDocumentRequest

```json
{
  "status": "Not Valid",
  "note": "The photo is blurry."
}
```

## Response shapes

**LoginResponse**

| Field | Type |
|---|---|
| `token` | string or null |
| `expiresAtUtc` | string(date-time) |
| `userId` | integer(int32) |
| `fullName` | string or null |
| `role` | string or null |

**UserResponse**

| Field | Type |
|---|---|
| `userId` | integer(int32) |
| `fullName` | string or null |
| `email` | string or null |
| `nationalId` | string or null |
| `role` | string or null |
| `isActive` | boolean |
| `createdAt` | string(date-time) |

**ApplicationDetail**

| Field | Type |
|---|---|
| `applicationId` | integer(int32) |
| `trackingNumber` | string or null |
| `intakeId` | integer(int32) |
| `programName` | string or null |
| `academicYear` | string or null |
| `applicationDeadline` | string(date) |
| `statusId` | integer(int32) |
| `status` | string or null |
| `createdAt` | string(date-time) |
| `submittedAt` | string(date-time) or null |
| `requiredDocuments` | DocumentTypeResponse[] |
| `documents` | ApplicationDocumentResponse[] |
| `flaggedDocuments` | ApplicationDocumentResponse[] |
| `timeline` | TimelineEntry[] |
| `studentId` | string or null |
| `canRespondToSeat` | boolean |
| `canDownloadAdmissionLetter` | boolean |

**ApplicationSummary**

| Field | Type |
|---|---|
| `applicationId` | integer(int32) |
| `trackingNumber` | string or null |
| `intakeId` | integer(int32) |
| `programName` | string or null |
| `academicYear` | string or null |
| `statusId` | integer(int32) |
| `status` | string or null |
| `createdAt` | string(date-time) |
| `submittedAt` | string(date-time) or null |

**OpenProgramResponse**

| Field | Type |
|---|---|
| `intakeId` | integer(int32) |
| `programId` | integer(int32) |
| `programName` | string or null |
| `departmentName` | string or null |
| `durationYears` | integer(int32) |
| `minGrade12Result` | number(double) |
| `requiredDocuments` | DocumentTypeResponse[] |
| `academicYear` | string or null |
| `startDate` | string(date) |
| `applicationDeadline` | string(date) |
| `seatsLeft` | integer(int32) |
| `isOpen` | boolean |

**NotificationResponse**

| Field | Type |
|---|---|
| `notificationId` | integer(int32) |
| `applicationId` | integer(int32) |
| `trackingNumber` | string or null |
| `message` | string or null |
| `isRead` | boolean |
| `createdAt` | string(date-time) |
| `emailStatus` | string or null |

**QueueItem**

| Field | Type |
|---|---|
| `applicationId` | integer(int32) |
| `trackingNumber` | string or null |
| `applicantName` | string or null |
| `programId` | integer(int32) |
| `programName` | string or null |
| `academicYear` | string or null |
| `statusId` | integer(int32) |
| `status` | string or null |
| `submittedAt` | string(date-time) or null |

**RegistrarApplicationDetail**

| Field | Type |
|---|---|
| `application` | ApplicationDetail |
| `applicant` | ApplicantInfo |

**ApplicationReport**

| Field | Type |
|---|---|
| `generatedAtUtc` | string(date-time) |
| `intakeId` | integer(int32) or null |
| `isEmpty` | boolean |
| `message` | string or null |
| `rows` | ReportRow[] |

**ReportRow**

| Field | Type |
|---|---|
| `intakeId` | integer(int32) |
| `programId` | integer(int32) |
| `programName` | string or null |
| `academicYear` | string or null |
| `capacity` | integer(int32) |
| `seatsUsed` | integer(int32) |
| `seatsLeft` | integer(int32) |
| `totalApplications` | integer(int32) |
| `countsByStatus` | StatusCount[] |

**IntakeResponse**

| Field | Type |
|---|---|
| `intakeId` | integer(int32) |
| `programId` | integer(int32) |
| `programName` | string or null |
| `academicYear` | string or null |
| `startDate` | string(date) |
| `applicationDeadline` | string(date) |
| `capacity` | integer(int32) |
| `seatsUsed` | integer(int32) |
| `seatsLeft` | integer(int32) |
| `isOpen` | boolean |

**ProgramResponse**

| Field | Type |
|---|---|
| `programId` | integer(int32) |
| `departmentId` | integer(int32) |
| `departmentName` | string or null |
| `programName` | string or null |
| `durationYears` | integer(int32) |
| `minGrade12Result` | number(double) |
| `isActive` | boolean |
| `requiredDocuments` | DocumentTypeResponse[] |

**ProfileResponse**

| Field | Type |
|---|---|
| `userId` | integer(int32) |
| `fullName` | string or null |
| `email` | string or null |
| `dateOfBirth` | string(date) |
| `gender` | string or null |
| `phone` | string or null |
| `regionId` | integer(int32) |
| `regionName` | string or null |
| `zoneId` | integer(int32) |
| `zoneName` | string or null |
| `previousSchool` | string or null |
| `graduationYear` | integer(int32) |
| `grade12Result` | number(double) |
| `updatedAt` | string(date-time) |
