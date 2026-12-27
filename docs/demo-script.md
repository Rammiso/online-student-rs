# Demo script (about 12 minutes, in Swagger)

Preparation (once, before the demo):

```bash
docker compose --profile mail up -d      # SQL Server and MailHog
# in .env: Email__Provider=Smtp, Seed__AdminPassword, Seed__DemoPassword
dotnet run --project src/OnlineSrs.Api   # creates the database and the sample data
```

Open three browser tabs: Swagger <http://localhost:5080/swagger>, MailHog <http://localhost:8025>, and (for the database part) a SQL tool or terminal.
Passwords are in your `.env`. To log in: call `POST /api/auth/login`, copy the `token`, press **Authorize**, paste it, press **Authorize** again.

## 1. Database (2 min)

1. `dotnet ef database update --project src/OnlineSrs.Api` (or just start the API in Development).
2. In SQL: `SELECT name FROM sys.tables` shows 17 tables. `SELECT * FROM ApplicationStatus` and `SELECT * FROM StatusTransition` show the seed data.
3. Run `docs/db-verify.sql`. It tries a second active application, a rejection without a note, a duplicate national ID and a deadline after the start date. Every row says `PASS`, which means the database refused it.

## 2. Applicant (4 min)

| Step | Call | Show |
|---|---|---|
| Register | `POST /api/auth/register` | 201, password stored hashed |
| Same email again | `POST /api/auth/register` | 409 that names the email |
| Short password | `POST /api/auth/register` with 7 characters | 400, message beside the field |
| Wrong password | `POST /api/auth/login` | 401, generic message |
| Log in, Authorize | `POST /api/auth/login` | token and role |
| Wrong role | `GET /api/admin/registrars` | 403 |
| Profile | `PUT /api/applicant/profile` with grade 701, then 540.5 | field error, then saved |
| Browse | `GET /api/programs/open` | open intake with seats left, closed intake with `isOpen: false` |
| Apply | `POST /api/applications` | draft with tracking number |
| Apply again | `POST /api/applications` | 409 `BR-01` |
| Closed intake | `POST /api/applications` with the closed intake | 422 `BR-02` |
| Submit too early | `POST /api/applications/{id}/submit` | 422 listing the missing documents |
| Upload | `PUT /api/applications/{id}/documents/{typeId}` with a PDF | listed under its document name |
| Bad file | upload an `.exe` renamed to `.pdf` | 422 `FILE_TYPE_INVALID` |
| Submit | `POST /api/applications/{id}/submit` | status Submitted |
| Locked | upload again | 409 `BR-05` |
| Bell | `GET /api/notifications/unread-count`, then MailHog | count 1, email in MailHog |

## 3. Registrar (3 min)

Log in as `registrar@srs.local`.

1. `GET /api/registrar/applications` with a program filter: the queue. An applicant token returns 403.
2. `POST .../open-review`: status Under Review, the applicant is notified.
3. `PUT .../documents/{id}/verification`: mark one document `Verified`, another `Not Valid` with a note. Without a note: 422.
4. `POST .../return` with a note: Returned for Correction. As the applicant: the note and the flagged document show; replace the file; submit again (works even after the deadline).
5. `POST .../approve` after verifying every document: Approved. Without verified documents: 422 `BR-04`.
6. On a full intake: `approve` returns 409 `BR-03` with `suggestedAction: waitlist`. Use `POST .../waitlist`.
7. `POST .../reject` without a reason: 422 `BR-08`.

## 4. Seat, waitlist and letter (2 min)

1. As the approved applicant: `GET /api/applications/{id}/admission-letter` downloads a PDF.
2. `POST .../decline`: the seat goes to the applicant who was waitlisted first (history row with no user). Log in as that applicant: status Approved.
3. `POST .../accept`: Enrolled with a student ID such as `STU-2027-004217`.
4. `POST .../decline` on the Enrolled application: 409 `BR-07`.

## 5. Administrator (1 min)

Log in as `admin@srs.local`.

1. `POST /api/admin/registrars`, then `.../deactivate`, then log in as that registrar: refused with the generic 401.
2. `GET /api/admin/reports/applications?intakeId=...`: counts per status, seats used against capacity.
3. `GET /api/admin/reports/applications/export?format=csv`: the same figures as a file.

The same walk-through, without clicking, is `http/smoke.http`.
