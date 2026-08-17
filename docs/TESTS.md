# Testing Guide

> How tests are organized in this repo, what exists today (Phase 0), and how to run them.

Related: [Implementation & test plan](./BOTS_IMPLEMENTATION_PLAN.md) (phases, future tests, test case IDs).

---

## Overview

| Project | Type | What it tests | Needs Docker? |
|---|---|---|---|
| `tests/YouTubeClone.UnitTests` | Unit | Domain rules in isolation | No |
| `tests/YouTubeClone.IntegrationTests` | Integration | Real API + real Postgres | Yes (Docker Desktop running) |

**Stack:** xUnit, FluentAssertions (integration), Testcontainers (integration Postgres), `WebApplicationFactory` (in-memory API host).

**Not in CI yet:** integration tests (they need Docker). CI runs unit tests + web lint/typecheck only.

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

### Current tests — `VideoTests.cs`

| Test | ID (plan) | What it verifies |
|---|---|---|
| `Create_WithValidTitle_SetsUploadingStatus` | — | `Video.Create(...)` trims title, sets `Status = Uploading`, copies channel/visibility |
| `Create_WithEmptyTitle_Throws` (3 cases) | — | `null`, `""`, `"   "` title → `ArgumentException` |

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

### Why `public partial class Program` in `Api/Program.cs`?

Integration tests need to reference the API entry point. The `partial Program` class in `Program.cs` lets `WebApplicationFactory<Program>` host the app inside the test process.

---

## Test pyramid (current vs planned)

```
        ┌─────────────┐
        │  E2E        │  Playwright — Phase 3+ (not added yet)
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
