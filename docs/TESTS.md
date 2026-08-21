# Testing Guide

> How tests are organized in this repo, what exists today (Phase 0–2), and how to run them.

Related: [Implementation & test plan](./BOTS_IMPLEMENTATION_PLAN.md) (phases, future tests, test case IDs).

---

## Overview

| Project | Type | What it tests | Needs Docker? |
|---|---|---|---|
| `tests/YouTubeClone.UnitTests` | Unit | Domain rules in isolation | No |
| `tests/YouTubeClone.IntegrationTests` | Integration | Real API + real Postgres | Yes (Docker Desktop running) |
| `web/e2e` | Playwright E2E | Real browser against the local web + API stack | Yes (local Compose stack running) |

**Stack:** xUnit, FluentAssertions (integration), Testcontainers (integration Postgres), `WebApplicationFactory` (in-memory API host).

**Not in CI yet:** integration tests and Playwright E2E (they need Docker / a running local app stack). CI runs unit tests + web lint/typecheck only.

---

## Running tests

From the repo root (ensure .NET 8 SDK is on your PATH):

```bash
# Unit tests only — fast, no Docker
dotnet test tests/YouTubeClone.UnitTests

# Integration tests — requires Docker Desktop running
dotnet test tests/YouTubeClone.IntegrationTests

# Everything
dotnet test YouTubeClone.sln
```

Integration tests spin up a **temporary** Postgres container via Testcontainers. They do **not** use your Compose Postgres on port 5433/5432. The container is created at test start and destroyed when tests finish.

---

## Unit tests

**Location:** `tests/YouTubeClone.UnitTests/`

**References:** `YouTubeClone.Domain`, `YouTubeClone.Application`

Unit tests check **business rules** without a database, HTTP, or Docker. They should stay fast and deterministic.

### Current tests — `VideoTests.cs` + `VideoStateTests.cs` + `FfmpegArgBuilderTests.cs` + `TranscodeJobHandlerTests.cs`

| Test | ID (plan) | What it verifies |
|---|---|---|
| `Create_WithValidTitle_SetsUploadingStatus` | — | `Video.Create(...)` trims title, sets `Status = Uploading`, copies channel/visibility |
| `Create_WithEmptyTitle_Throws` (3 cases) | — | `null`, `""`, `"   "` title → `ArgumentException` |
| `MarkUploaded_WhenAlreadyUploaded_IsIdempotent` | — | Second `MarkUploaded()` is safe |
| `MarkUploaded_WithoutKey_Throws` | — | Cannot complete without S3 key |
| `AssignOriginalKey_WhenReady_Throws` | — | Key cannot change after processing |
| `SoftDelete_HidesIncompleteUpload` | T1.4 | Abandoned upload is marked deleted |
| `MarkProcessing_FromUploaded_SetsProcessing` | T2.2 | `uploaded` → `processing` |
| `MarkReady_FromProcessing_SetsDimensions` | T2.2 | `processing` → `ready` with duration/size |
| `MarkFailed_FromProcessing_SetsReason` | T2.2 | `processing` → `failed` |
| `CappedEvenHeight_NeverUpscales` | T2.1 | HQ/LQ heights never exceed source |
| `ObjectKeys_UseVideoPrefix` | T2.1 | `videos/{id}/hq.mp4|lq.mp4|thumb.jpg` |
| `SuccessfulTranscode_MarksReadyAndWritesOutputs` | T2.2 | Handler uploads renditions and marks `ready` |
| `LastReceive_MarksFailedAndRethrows` | T2.3 | After max receives, status is `failed` |
| `PresignUsesHttp_WhenPublicUrlIsHttp_IsTrue` | T1.1 | Compose MinIO presign uses HTTP |
| `CreatePresignedPut_ForComposeMinio_UsesHttpLocalhostNotInternalHost` | T1.1 | Browser URL is `http://127.0.0.1:9000`, not `minio` / HTTPS / `localhost` cookies |

Example under test:

```csharp
var video = Video.Create(channelId, "  Hello World  ", "desc", VideoVisibility.Public);
// Expect: Title = "Hello World", Status = Uploading
```

**When to add unit tests:** domain invariants, status transitions, authz helpers, FFmpeg argument builders (Phase 2+). Prefer testing pure logic here before wiring HTTP or infrastructure.

---

## Integration tests

**Location:** `tests/YouTubeClone.IntegrationTests/`

**References:** `YouTubeClone.Api` (pulls in Infrastructure, Application, Domain)

Integration tests boot the **real ASP.NET Core app** and talk to it over HTTP, backed by a **real Postgres** instance in Docker.

### How `HealthEndpointTests` works

1. **Setup (`InitializeAsync`)**
   - Testcontainers starts `postgres:16-alpine`
   - `WebApplicationFactory<Program>` builds the API in-process
   - Connection string is overridden to point at the test container
   - `ApplyMigrationsOnStartup = true` so EF creates tables before requests

2. **Tests**
   - `GET /health` → expect HTTP 200
   - `GET /health/ready` → expect HTTP 200 (includes Postgres health check)

3. **Teardown (`DisposeAsync`)**
   - Disposes HTTP client, factory, and Postgres container

| Test | ID (plan) | What it verifies |
|---|---|---|
| `Health_ReturnsOk` | T0.1 (partial) | API liveness endpoint works |
| `HealthReady_ReturnsOk_WhenPostgresIsUp` | T0.1 | API + Postgres + migrations work together |

### Phase 1 — `VideoUploadTests.cs`

Uses **TestAuthHandler** (`X-Test-User` header) and in-memory fakes for storage/queue (no MinIO required in tests).

| Test | ID (plan) | What it verifies |
|---|---|---|
| `CreatePutComplete_SetsUploadedStatusAndEnqueuesJob` | T1.1 | Create → fake PUT → complete → `Uploaded` + SQS message + appears in My Videos |
| `Upload_RefreshDuringPut_DeletesIncompleteSession` | T1.4 | Refresh mid-PUT: DELETE session → gone from list, complete 404 |
| `Upload_RefreshAfterPut_CompletesUpload` | T1.4 | Refresh after bytes landed: complete still marks `Uploaded` |
| `List_AbandonsIncompleteUploadingVideos` | T1.4 | Opening My Videos soft-deletes leftover `Uploading` rows |
| `Complete_WithoutObject_Returns400` | T1.2 | Complete before object exists → 400 |
| `Complete_Twice_IsIdempotent` | T1.2 | Second complete is safe; one queue message |
| `Create_WithoutAuth_Returns401` | T1.3 | Protected endpoints require auth |
| `Patch_ByOtherUser_Returns404` | T1.3 | Ownership enforced (other user's video → 404) |
| `Delete_UploadingVideo_IsIdempotent` | T1.4 | Cancel/delete twice is safe |
| `Delete_ByOtherUser_Returns404` | T1.3 | Other user cannot delete your video |

### Why `public partial class Program` in `Api/Program.cs`?

Integration tests need to reference the API entry point. The `partial Program` class in `Program.cs` lets `WebApplicationFactory<Program>` host the app inside the test process.

---

## Test pyramid (current vs planned)

```
        ┌─────────────┐
        │  E2E        │  Playwright — Phase 3 smoke tests added
        ├─────────────┤
        │ Integration │  Health today; upload/queue in Phase 1–2
        ├─────────────┤
        │ Unit        │  Video.Create today; grows each phase
        └─────────────┘
```

See [BOTS_IMPLEMENTATION_PLAN.md §2](./BOTS_IMPLEMENTATION_PLAN.md#2-testing-strategy) and [Appendix — Test case IDs](./BOTS_IMPLEMENTATION_PLAN.md#appendix--test-case-ids-quick-reference) for the full roadmap (T1.x upload, T2.x FFmpeg, T3.x E2E, etc.).

---

## CI (GitHub Actions)

**Workflow:** `.github/workflows/ci.yml`

On push/PR to `main` or `master`:

1. `dotnet restore` + `dotnet build` (Release)
2. `dotnet test` — **unit tests only**
3. `npm ci` + `npm run lint` + `npx tsc --noEmit` in `web/`

Integration tests are intentionally local/nightly for now because GitHub-hosted runners need Docker available and Testcontainers adds ~25s+ per run. Add them to CI when the suite is stable and worth the cost.

---

## Playwright E2E

**Location:** `web/e2e/`

**Config:** `web/playwright.config.ts`

**Current smoke coverage**

| Test | What it verifies |
|---|---|
| `auth.spec.ts` | Create account from the login page and land in an authenticated shell |
| `library-menu.spec.ts` | Upload a file via the real UI, then change visibility and delete from the three-dots card menu |

**How to run**

Start the local stack first:

```bash
docker compose -f docker/docker-compose.yml up --build
```

Then run Playwright from `web/`:

```bash
npx playwright install chromium
npm run test:e2e
```

Notes:
- The upload smoke test uses Playwright's in-memory file upload support, so no fixture video file is required.
- The current E2E suite assumes `web` is on `http://localhost:3000` and `api` is on `http://localhost:8080`.

---

## Troubleshooting

### Integration tests fail: "Docker is either not running or misconfigured"

- Start **Docker Desktop** and wait until it's ready
- Verify: `docker ps`

### Unit tests pass locally but build fails in CI

- Run `dotnet build YouTubeClone.sln -c Release` locally
- Ensure new packages are committed in `.csproj` files

### Integration tests pass but Compose stack fails

- Compose and Testcontainers are **separate** Postgres instances
- Compose issues (e.g. port 5432 in use) do not affect Testcontainers tests
- See [README](../README.md) for Compose port mapping (`5433:5432`)

---

## Adding a new test (cheatsheet)

**Unit test**

1. Add a file under `tests/YouTubeClone.UnitTests/`
2. Reference Domain (or Application) only — no `AppDbContext`, no HTTP
3. Run: `dotnet test tests/YouTubeClone.UnitTests`

**Integration test**

1. Add a file under `tests/YouTubeClone.IntegrationTests/`
2. Reuse the Testcontainers + `WebApplicationFactory` pattern from `HealthEndpointTests.cs`
3. Override config via `builder.UseSetting(...)` as needed
4. Run: `dotnet test tests/YouTubeClone.IntegrationTests` (Docker required)

**Slow tests (Phase 2+ FFmpeg)**

Mark with `[Trait("Category", "Slow")]` and exclude in fast CI:

```bash
dotnet test --filter "Category!=Slow"
```

---

## Phase 0 exit criteria (testing)

- [x] Unit tests for domain (`Video.Create`)
- [x] Integration tests for `/health` and `/health/ready`
- [x] CI runs unit tests + web checks
- [ ] Full Compose smoke (manual): `docker compose up` → hit health URLs

## Phase 2 exit criteria (testing)

- [x] Unit tests for FFmpeg args (no upscale) and status machine
- [x] Unit tests for transcode handler success / fail-after-retries
- [ ] Slow worker FFmpeg test against a fixture MP4
- [ ] Manual: upload → worker → watch LQ/HQ
