# Online Student Registration System

Back end of the Online Student Registration System, a course project for Event-Driven Programming
(Department of Software Engineering). Applicants apply online, the registrar office reviews and
decides, and admitted applicants confirm their seat.

**Stack:** ASP.NET Core 8 Web API, Entity Framework Core 8, SQL Server 2022 (Docker), Swagger/OpenAPI.

All 22 user stories (US-01 to US-22) and the 10 business rules are implemented. See
[docs/backend-implementation-plan.md](docs/backend-implementation-plan.md) for the design and decisions, and
[docs/traceability.md](docs/traceability.md) for the story, endpoint, table and test of every requirement.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`global.json` pins the SDK to 8.x)
- Docker with the Compose plugin (`docker compose version` must work)

## Run it

```bash
# 1. Settings. Copy the template and set a strong SQL Server password.
cp .env.example .env

# 2. Start SQL Server (wait until it shows "healthy").
docker compose up -d
docker compose ps

# 3. Restore tools and packages, then start the API.
dotnet tool restore
dotnet run --project src/OnlineSrs.Api
```

The API listens on <http://localhost:5080> and opens Swagger UI at <http://localhost:5080/swagger>.
Check it with <http://localhost:5080/api/health>, which should answer:

```json
{ "status": "healthy", "database": "ok" }
```

In Development the API reads `.env` from the repository root, so the password is entered once and used by both
Docker and the API. Environment variables take priority over `.env`.

Optional: `docker compose --profile mail up -d` also starts MailHog, which catches the notification emails
(web UI <http://localhost:8025>). Set `Email__Provider=Smtp` in `.env` to send them there. With the default
`Log`, the emails are only written to the API log.

Stop everything with `docker compose down`. Add `-v` to also delete the database volume.

## Demo accounts and sample data

In Development the API creates the database on startup and adds the accounts and sample data below, when
`Seed__AdminPassword` and `Seed__DemoPassword` are set in `.env` (see `.env.example`). Nothing is created when they are empty.

| Role | Email | Password |
|---|---|---|
| Administrator | `admin@srs.local` (or `Seed__AdminEmail`) | `Seed__AdminPassword` from `.env` |
| Registrar Officer | `registrar@srs.local` | `Seed__DemoPassword` from `.env` |
| Applicant | `applicant@srs.local` (profile saved, Grade 12 result 560) | `Seed__DemoPassword` from `.env` |
| Applicant | `seat.holder@srs.local` (holds the one approved seat of an intake) | `Seed__DemoPassword` from `.env` |

Sample data: two departments, three programs with required documents, and four intakes: one open, one closed, one with 1 seat left
and one with 50 seats. Dates move with the current date, so the open intake stays open.

To try the API: open <http://localhost:5080/swagger>, call `POST /api/auth/login`, copy the token into **Authorize**, then call the endpoints
of that role. The file [`http/smoke.http`](http/smoke.http) walks through the whole life of an application (register, profile, apply, upload,
submit, review, approve, accept, admission letter, report). Open it in VS Code with the REST Client extension, or in a JetBrains IDE.

## Endpoints by role

| Role | Endpoints (all under `/api`) |
|---|---|
| Public | `GET /health`, `POST /auth/register`, `POST /auth/login` |
| Any signed-in user | `GET /auth/me`, `GET /lookups/regions`, `/lookups/regions/{id}/zones`, `/lookups/document-types` |
| Applicant | `/applicant/profile`, `GET /programs/open`, `/applications` (start, list, detail, by tracking number, submit, accept, decline, admission letter), `PUT /applications/{id}/documents/{typeId}`, `/notifications` |
| Registrar Officer | `/registrar/applications` (queue, detail, open-review, document verification, return, approve, reject, waitlist), document download |
| Administrator | `/admin/registrars`, `/admin/departments`, `/admin/programs`, `/admin/intakes`, `/admin/reports/applications` (+ `/export`) |

Every error is `application/problem+json` with a `code` (for example `BR-01`, `BR-03`, `BR-07`) so you can see which rule fired.

## Database

The 17 tables of Deliverable 2 are created by the EF Core migration in `src/OnlineSrs.Api/Data/Migrations`.

- **Development:** the API applies pending migrations on startup. Set `Database:AutoMigrate=false` to turn this off.
- **Any other environment:** apply the migration explicitly, with one of
  ```bash
  dotnet ef database update --project src/OnlineSrs.Api      # needs the connection string in the environment
  sqlcmd -C -S <server> -U <user> -d OnlineSrs -i docs/db/schema.sql   # idempotent script, no .NET needed
  ```
- **Regenerate `docs/db/schema.sql`** after every new migration:
  `dotnet ef migrations script --idempotent --project src/OnlineSrs.Api -o docs/db/schema.sql`
- **Check the constraints:** `docs/db-verify.sql` tries bad data inside a rolled-back transaction. Every case should print `PASS`.
  ```bash
  set -a; . ./.env; set +a
  docker exec -i onlinesrs-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -d OnlineSrs < docs/db-verify.sql
  ```

## Run the tests

```bash
dotnet test
```

The tests (xUnit) cover the business rules and the access rules. They start the API in memory and replace SQL Server with a fake, so they do
not need Docker. The database itself is checked by `docs/db-verify.sql` and `python3 docs/db/compare_dictionary.py`
(needs the SQL Server container running).

## Configuration

| Setting | Where | Purpose |
|---|---|---|
| `MSSQL_SA_PASSWORD` | `.env` | SQL Server `sa` password, used by Docker and by the API |
| `MSSQL_PORT` | `.env` | Host port for SQL Server (default 1433) |
| `ConnectionStrings__DefaultConnection` | environment variable | Full connection string. Needed only if you change the port or server |
| `Cors:AllowedOrigins` | `appsettings.json` | Front-end origins allowed to call the API (default `http://localhost:5173`) |
| `Jwt__Key` | `.env` | Token signing key, at least 32 characters. The API refuses to start without it |
| `Email__Provider` | `.env` or environment | `Log` (default) writes emails to the log. `Smtp` sends them to MailHog (`docker compose --profile mail up -d`, web UI <http://localhost:8025>) |
| `Storage__UploadsPath` | environment | Folder for uploaded documents (default `uploads/`, not committed) |
| `Seed__AdminEmail`, `Seed__AdminPassword` | `.env` | Development only: the administrator account created at startup (none if the password is empty) |

No secrets are committed. `.env` is ignored by git.

## Project layout

```
docker-compose.yml          SQL Server (and optional MailHog)
src/OnlineSrs.Api/          ASP.NET Core Web API (Controllers, Data, Dtos, Infrastructure)
tests/OnlineSrs.Tests/      xUnit tests
docs/                       implementation plan, traceability matrix, db-verify.sql, db/schema.sql
```

## Team and contributions

Group 2, Event-Driven Programming (Department of Software Engineering). Each part was committed and merged through its own branch.

| Member | Part | Stories and rules |
|---|---|---|
| Musab Hassen | Project lead: repository, database (17 tables, constraints, seed data), security, workflow engine, seat and waitlist logic, registrar decisions, merges | US-10, US-15, US-16 (core), BR-03, BR-07, BR-08, BR-09 |
| Yasin Husen | Authentication, accounts and health endpoint | US-01, US-02, US-20, BR-06, BR-10 |
| Gifti Hussein | Admin setup, applicant profile and browsing | US-03, US-04, US-18, US-19 |
| Barento Hashum | Applications, documents and notifications | US-05 to US-09, US-11, BR-01, BR-02, BR-04, BR-05 |
| Hanan Umer | Registrar API, admission letter, reports, smoke test and traceability | US-12 to US-14, US-17, US-21, US-22 |

## Documents

- [API contract for the front end](docs/api-contract.md)
- [Demo script](docs/demo-script.md)
- [Implementation plan and decisions](docs/backend-implementation-plan.md)
- [Traceability matrix](docs/traceability.md)
- [Smoke test](http/smoke.http)

## Troubleshooting

- **`docker: unknown command: docker compose`**: install the Compose plugin
  (for example `sudo apt install docker-compose-v2` on Ubuntu, or follow the
  [Docker docs](https://docs.docker.com/compose/install/linux/)).
- **`/api/health` returns 503**: SQL Server is not running or the password in `.env` does not match the one the
  container was first created with. Run `docker compose down -v` and start again.
- **Port 5080 or 1433 already in use**: stop the other process, or change `MSSQL_PORT` in `.env`
  and `applicationUrl` in `src/OnlineSrs.Api/Properties/launchSettings.json`.
