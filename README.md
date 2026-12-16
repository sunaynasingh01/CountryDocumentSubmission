# Country Document Submission API

A local ASP.NET Core 10 Web API implementing the fixed two-step Country Decision and Country Distribution workflow. SQLite is used as the relational database and documents are stored on the local file system.

## Prerequisites
- .NET 10 SDK
- Visual Studio 2026 (or another .NET 10-compatible IDE)

## Configure the JWT signing key
The signing key is intentionally not committed. Configure a random secret of at least 32 UTF-8 bytes using .NET User Secrets:

```powershell
cd CountryDocument.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:SigningKey" "REPLACE_WITH_A_RANDOM_SECRET_AT_LEAST_32_CHARACTERS"
```

Do not use the example key in a shared or production environment. For production, use a managed identity provider, secret manager, HTTPS, key rotation, refresh-token/revocation strategy, rate limiting and security monitoring.

## Run the API
From the solution folder:

```powershell
dotnet restore
dotnet build
dotnet run --project .\CountryDocument.Api\CountryDocument.Api.csproj
```

Open the Swagger URL printed by the application (the included launch profile uses `https://localhost:7225/swagger` or `http://localhost:5026/swagger`). EF Core migrations are applied at startup. The application seeds fictional India and Australia users if they do not already exist.

## Demo accounts
All four seeded demo users use the local-only password `Demo@123`. Change these credentials before any shared deployment.

| User | Email | Role | Country |
|---|---|---|---|
| India Editor | india.editor@example.com | Editor | India |
| India Reviewer | india.reviewer@example.com | Reviewer | India |
| Australia Editor | australia.editor@example.com | Editor | Australia |
| Australia Reviewer | australia.reviewer@example.com | Reviewer | Australia |

## Authenticate in Swagger
1. Call `POST /api/Auth/login` with an email and password.
2. Copy `accessToken` from the response.
3. Click **Authorize** in Swagger and paste `Bearer <accessToken>` (or the token if Swagger's HTTP bearer prompt adds the prefix).
4. Call protected endpoints. The API no longer accepts `X-User-Id`; identity is taken from the validated JWT and the active user is rechecked in the database.

Example login body:

```json
{ "email": "india.editor@example.com", "password": "Demo@123" }
```

## Workflow endpoints
- `POST /api/Submissions` — Editor creates a draft in their own country.
- `POST /api/Submissions/{id}/documents` — creator uploads PDF/DOCX (max 10 MB); each upload creates a new immutable snapshot.
- `POST /api/Submissions/{id}/submit` — creator assigns an active same-country Reviewer and submits.
- `GET /api/Submissions/{id}` — authorized creator or assigned Reviewer reads submission details and snapshot metadata.
- `GET /api/Submissions/{id}/documents/{snapshotId}/download` — authorized creator or assigned Reviewer downloads a snapshot.
- `POST /api/Submissions/{id}/review` — assigned Reviewer approves or returns with a comment.
- `POST /api/Submissions/{id}/distribute` — creator records a recipient after approval.
- `GET /api/Audit/submissions/{id}` — authorized creator or assigned Reviewer reads audit history.
- `GET /api/countries/{countryId}/reviewers` — authenticated same-country user lists active reviewers.
- `GET /api/Countries` — authenticated user sees their own country only.

## Workflow and authorization assumptions
- Workflow is fixed: Country Decision (submit/review) then Country Distribution. Users cannot add or reorder steps.
- A submission is owned by its creating Editor. For this implementation, only that creator may upload, submit or distribute it. This is a deliberate stricter ownership rule; the assignment requires country-scoped role authorization but does not explicitly state creator-only ownership.
- Only an active Reviewer assigned to the submission and belonging to the same country can review it.
- Only the creator and currently assigned Reviewer can read the submission, its documents and audit history. Other users, including users in a different country, are denied.
- Returning a submission requires a review comment. A returned submission may receive a new version and be resubmitted.
- Snapshot metadata and files are append-only. SQLite triggers reject UPDATE/DELETE against snapshot rows; the API exposes no snapshot mutation endpoint.
- Distribution is a recorded workflow completion only; no external delivery or notification is performed.
- Authentication is local JWT authentication with seeded demo credentials. It is not a production identity solution. Authorization is enforced on every protected resource endpoint, including country and assignment checks.
- PDF and DOCX are accepted by extension and basic file signature; maximum upload size is 10 MB. This is not a full malware scan or comprehensive file-format validation.
- The local file store is intended for this exercise. Production deployments should use private object storage, malware scanning, encryption, lifecycle controls and backups.

## Run automated tests

```powershell
dotnet test .\CountryDocument.Api.Tests\CountryDocument.Api.Tests.csproj
```

The test project currently covers password hashing and authenticated identity claim extraction. Before production use, expand this with HTTP integration tests for the complete workflow, cross-country access, assigned/unassigned reviewer behavior, document downloads, immutable snapshot triggers, audit authorization and distribution state transitions.

## Database and files
- SQLite database: `CountryDocument.Api/CountryDocument.db` (local development data).
- Migrations are applied at startup using `Database.Migrate()`. Back up the SQLite database before upgrading an existing local database.
- GitHub does not preview SQLite files; download the file and open it using DB Browser for SQLite.

## Important trade-offs
- SQLite and local disk keep the exercise simple and runnable on Windows; they are not a horizontally scalable production storage design.
- JWTs are short-lived and self-contained. There is no refresh token or immediate token revocation; disabling a user blocks API calls because the user is rechecked in the database, but role changes should also be revalidated from DB for high-security deployments.
- Role claims are signed into the JWT. If roles can change, shorten token lifetime or derive permissions from the database on each request.
- The API uses explicit controller-level resource checks in addition to role checks; this prevents a valid same-role user from accessing another user's submission.
