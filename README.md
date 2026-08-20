# YouTube Clone

Side project: .NET API + worker, Next.js web, local Docker stack, AWS later.

## Docs

- [Architecture](docs/BOTS_ARCHITECTURE_PLAN.md)
- [Implementation & test plan](docs/BOTS_IMPLEMENTATION_PLAN.md)
- [How it works (Phase 1)](docs/BOTS_HOW_IT_WORKS.md)
- [Testing guide](docs/TESTS.md)

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`~/.dotnet` is fine)
- Node.js 22+
- Docker Desktop

## Local stack (Phase 0–2)

From the repo root:

```bash
docker compose -f docker/docker-compose.yml up --build
```

When healthy:

| Service | URL |
|---|---|
| Web | http://localhost:3000 |
| Dev login | http://localhost:3000/login |
| Upload | http://localhost:3000/upload |
| My videos | http://localhost:3000/my-videos |
| Watch | http://localhost:3000/watch/{id} |
| API | http://localhost:8080 |
| API health | http://localhost:8080/health |
| API ready | http://localhost:8080/health/ready |
| Swagger | http://localhost:8080/swagger |
| MinIO console | http://localhost:9001 (`minioadmin` / `minioadmin`) |
| MinIO API (browser) | http://127.0.0.1:9000 |
| ElasticMQ | http://localhost:9324 |

Migrations apply automatically when the API starts (`ApplyMigrationsOnStartup`).

Stop / clean:

```bash
docker compose -f docker/docker-compose.yml down
```

## Develop without full Compose

```bash
# Postgres only
docker compose -f docker/docker-compose.yml up postgres -d

export PATH="$HOME/.dotnet:$PATH"
dotnet run --project src/YouTubeClone.Api

cd web && npm install && npm run dev
```

## Tests

See [docs/TESTS.md](docs/TESTS.md) for what each test does and how they fit together.

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test tests/YouTubeClone.UnitTests
dotnet test tests/YouTubeClone.IntegrationTests   # needs Docker for Testcontainers
```

## Solution layout

```
src/YouTubeClone.Api            ASP.NET Core API
src/YouTubeClone.Worker         Transcode worker (FFmpeg → LQ/HQ/thumb)
src/YouTubeClone.Domain         Entities / enums
src/YouTubeClone.Application    Application services
src/YouTubeClone.Infrastructure EF Core + AWS adapters (later)
web/                            Next.js frontend
docker/                         Compose + Dockerfiles
```
