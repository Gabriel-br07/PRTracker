# PRTracker

Workspace-oriented GitHub analytics dashboard: group repositories by workspace, keep signals fresh with webhook-driven updates, and integrate via a GitHub App–style flow.

## What this is

PRTracker is a full-stack application: a **Nuxt** SPA talks to an **ASP.NET Core** API backed by **PostgreSQL**. **Kafka** (optional for minimal API-only work) supports normalized GitHub events: the API can publish to Kafka when webhooks are configured, and the **Worker** consumes those topics (it **idles** if `Kafka__BootstrapServers` is unset). The worker’s processing is still evolving; it currently focuses on safe consumption and deduplication.

## Architecture (high level)

```mermaid
flowchart LR
  subgraph client [Frontend]
    Nuxt[Nuxt_app]
  end
  subgraph server [Backend]
    Api[PRTracker_Api]
    Worker[PRTracker_Worker]
  end
  subgraph infra [Local_Docker]
    PG[(PostgreSQL)]
    Kafka[Kafka_KRaft]
  end
  Nuxt -->|HTTP_API_cookies| Api
  Api --> PG
  Api -->|webhook_pipeline| Kafka
  Worker -->|optional_consumer| Kafka
  Worker --> PG
```

- **Frontend** ([`frontend/`](frontend/)): Nuxt 4, Vue 3, TypeScript, Pinia, Nuxt UI, Tailwind 4. Authenticated app routes under `/app/**` are client-rendered (`ssr: false`).
- **Backend** ([`backend/`](backend/)): .NET 10, EF Core + Npgsql, JWT access tokens in HttpOnly cookies (`POST /sessions`, OAuth via `/oauth/*`), GitHub/Google OAuth, GitHub App webhooks, optional Kafka producer/consumer.
- **Local infrastructure** ([`docker-compose.yml`](docker-compose.yml)): PostgreSQL 16, Kafka (Bitnami, KRaft), topic init, Kafka UI. There are **no Dockerfiles for the app** yet (see CI).

## Tech stack

| Area | Technologies |
|------|----------------|
| Frontend | Nuxt 4, Vue 3, TypeScript (strict), Pinia, Nuxt UI 4, Tailwind 4, Vitest, Playwright |
| Backend | ASP.NET Core, EF Core 10, Npgsql, Swashbuckle/OpenAPI, Confluent.Kafka |
| Data | PostgreSQL 16 |
| Messaging | Apache Kafka (KRaft) in Docker for local dev |
| API tooling | Optional [Bruno](https://www.usebruno.com/) collection under [`bruno/prtracker-api/`](bruno/prtracker-api/) |

## Prerequisites

- **Docker Desktop** — for PostgreSQL + Kafka (+ Kafka UI) via Compose
- **[.NET SDK 10](https://dotnet.microsoft.com/download)** — matches `net10.0` projects
- **[Bun](https://bun.sh/)** — lockfile is [`frontend/bun.lock`](frontend/bun.lock); CI uses `bun install --frozen-lockfile`
- **(Optional)** [Bruno](https://www.usebruno.com/) or [Bruno CLI](https://docs.usebruno.com/) — smoke tests against the HTTP API

## Getting started

### Step 0 — Clone the repository

```bash
git clone <repository-url>
cd PRTracker
```

### Step 1 — Environment file

From the **repository root**:

1. Copy [`.env.example`](.env.example) → `.env`
2. Edit `.env` and set real local values for at least: `POSTGRES_PASSWORD`, `ConnectionStrings__Postgres` (same password), `Session__JwtSigningKey`, `Session__RefreshTokenPepper`, `DevSeed__UserPassword`, and optionally `Kafka__BootstrapServers` if you use Kafka.

   If you still have a separate `.env.secrets` from an older setup, merge its variables into `.env` and delete `.env.secrets`.

`docker compose` loads `.env` for Postgres (and Compose variable substitution). **.NET apps** read configuration from **process environment variables** (shell, IDE launch profile, or the repo-root `.env` loaded automatically when you `dotnet run` the API from typical working directories).

**PowerShell — load `.env` into the current session** (optional; run from **`backend/`** after Docker is up):

```powershell
Get-Content ..\.env | ForEach-Object {
  if ($_ -match '^\s*#' -or $_ -match '^\s*$') { return }
  $pair = $_ -split '=', 2
  if ($pair.Length -eq 2) { Set-Item -Path "env:$($pair[0].Trim())" -Value $pair[1].Trim() }
}
```

### Step 2 — Start Docker (Postgres + Kafka + UI)

```bash
docker compose up -d
docker compose ps
```

- **PostgreSQL**: `localhost`, port `PRTRACKER_POSTGRES_PORT` (default **5432**)
- **Kafka (apps on the host)**: `localhost`, port `PRTRACKER_KAFKA_PORT` (default **9092**, EXTERNAL listener)
- **Kafka UI**: `http://localhost:8088` by default (`PRTRACKER_KAFKA_UI_PORT`)

Reset data volumes: `docker compose down --volumes`

### Step 3 — Bootstrap the database (migrations + dev seed)

Requires `ASPNETCORE_ENVIRONMENT=Development` and `DevSeed__Enabled=true` (see `.env.example` and [`backend/PRTracker.Api/appsettings.Development.json`](backend/PRTracker.Api/appsettings.Development.json)).

```bash
cd backend
dotnet tool restore
dotnet run --project PRTracker.Api/PRTracker.Api.csproj -- bootstrap
```

Re-running bootstrap is **idempotent**.

### Step 4 — Run the API

```bash
cd backend
dotnet run --project PRTracker.Api/PRTracker.Api.csproj
```

See **[Local URLs and ports](#local-urls-and-ports)** for the listening URL and how to align it with the frontend.

**Health check:** `GET /healthz` on your API base URL (e.g. `/healthz`).

In **Development**, OpenAPI/Swagger UI is at `/swagger` (see [`docs/api-inventory.md`](docs/api-inventory.md)).

### Step 5 — Run the Worker (optional)

Needed if you want the Kafka consumer running locally (it **idles** when `Kafka__BootstrapServers` is empty):

```bash
cd backend
dotnet run --project PRTracker.Worker/PRTracker.Worker.csproj
```

### Step 6 — Email + password session (dev user)

After bootstrap, the dev user has a password hash derived from `DevSeed__UserPassword`, and a default workspace exists (`DevSeed__UserEmail`, `DevSeed__WorkspaceName` in config).

- **POST** `/sessions` with JSON `{ "email": "<DevSeed__UserEmail>", "password": "<DevSeed__UserPassword>" }` — sets HttpOnly session cookies (JWT access + refresh + OWASP-style fingerprint binding) and optional CSRF cookie.
- **GET** `/sessions/current` — returns `{ userId }` when the access cookie is valid.

See also **OAuth** entry points: **GET** `/oauth/google` and **GET** `/oauth/github` (with `returnUrl` query); provider callback URLs remain **`/auth/callback/google`** and **`/auth/callback/github`** in your OAuth app registration.

### Step 7 — Frontend

```bash
cd frontend
bun install
bun run dev
```

Dev server defaults to `http://localhost:3000`. The SPA calls the API using `NUXT_PUBLIC_API_BASE_URL` (see [Local URLs and ports](#local-urls-and-ports)).

## Local URLs and ports

There is an intentional mismatch to be aware of:

| Component | Default |
|-----------|---------|
| Nuxt dev server | `http://localhost:3000` ([`Frontend__BaseUrl`](.env.example) in `.env`) |
| Nuxt → API | [`NUXT_PUBLIC_API_BASE_URL`](frontend/nuxt.config.ts) defaults to **`http://localhost:5000`** |
| `dotnet run` for the API (launch profile `http`) | [`launchSettings.json`](backend/PRTracker.Api/Properties/launchSettings.json) uses **`http://localhost:5288`** |

**Align them** using one of these (pick one):

- Run the API on port **5000** to match Nuxt (recommended for least frontend friction):

  ```powershell
  $env:ASPNETCORE_URLS = "http://localhost:5000"
  dotnet run --project PRTracker.Api/PRTracker.Api.csproj
  ```

  ```bash
  ASPNETCORE_URLS=http://localhost:5000 dotnet run --project PRTracker.Api/PRTracker.Api.csproj
  ```

- Or keep the API on **5288** and point the SPA at it:

  ```powershell
  $env:NUXT_PUBLIC_API_BASE_URL = "http://localhost:5288"
  ```

  ```bash
  NUXT_PUBLIC_API_BASE_URL=http://localhost:5288 bun run dev
  ```

## Scripts and commands

### Frontend ([`frontend/package.json`](frontend/package.json))

| Command | Purpose |
|---------|---------|
| `bun run dev` | Nuxt dev server |
| `bun run build` | Production build |
| `bun run lint` / `bun run lint:fix` | ESLint |
| `bun run format:check` / `bun run format` | Prettier |
| `bun run test` | Vitest (unit + integration suites) |
| `bun run test:e2e` | Playwright E2E |

### Backend (from [`backend/`](backend/))

| Command | Purpose |
|---------|---------|
| `dotnet restore PRTracker.sln` | Restore packages |
| `dotnet build PRTracker.sln -c Release` | Build |
| `dotnet test PRTracker.sln` | Unit + integration tests |
| `dotnet tool restore` | Local tools (e.g. `dotnet-ef`) |
| `dotnet run --project PRTracker.Api/PRTracker.Api.csproj -- bootstrap` | Migrations + dev seed |

**Manual EF migrations** (alternative to bootstrap):

```bash
cd backend
dotnet tool restore
dotnet tool run dotnet-ef database update --project PRTracker.Infrastructure/PRTracker.Infrastructure.csproj --startup-project PRTracker.Api/PRTracker.Api.csproj --context PRTracker.Infrastructure.Persistence.AppDbContext
```

Design-time `dotnet ef` expects **`ConnectionStrings__Postgres`** (or legacy **`PRTRACKER_POSTGRES_CONNECTION`**).

### Docker

| Command | Purpose |
|---------|---------|
| `docker compose up -d` | Start Postgres + Kafka + UI |
| `docker compose down --volumes` | Stop and remove volumes |

### Bruno (optional)

See [`bruno/prtracker-api/README.md`](bruno/prtracker-api/README.md) for the collection and CLI smoke runs.

## Project structure

| Path | Contents |
|------|----------|
| [`backend/`](backend/) | .NET solution: API, Application, Domain, Infrastructure, Worker, tests |
| [`frontend/`](frontend/) | Nuxt application |
| [`docs/`](docs/) | API inventory, validation checklist, CI reference snippets |
| [`bruno/prtracker-api/`](bruno/prtracker-api/) | Bruno API collection |
| [`.github/workflows/`](.github/workflows/) | CI (build, test, lint, format, E2E) |
| Root | [`docker-compose.yml`](docker-compose.yml), [`.env.example`](.env.example) |

## Environment variables

- **[`.env.example`](.env.example)** — single template for local development: ports, topic names, dev seed flags, and **placeholder** secrets (`CHANGE_ME`, etc.). Copy to **`.env`** (gitignored) and replace placeholders. **Never commit** a real `.env`.

.NET configuration uses the standard `__` nested key convention (e.g. `ConnectionStrings__Postgres`, `Session__JwtSigningKey`, `Kafka__BootstrapServers`). See [`.env.example`](.env.example) for the keys used locally.

## Development notes

- **Cookies and CSRF**: Access, refresh, and fingerprint cookies are HttpOnly; the JWT includes a `fp_hash` claim bound to the fingerprint cookie (mitigates token sidejacking per OWASP JWT guidance). Mutating requests that use cookie auth require the **`X-CSRF`** header (the frontend sets this when applicable). Details: [`docs/api-inventory.md`](docs/api-inventory.md).
- **GitHub webhooks**: `POST /github/webhooks` validates `X-Hub-Signature-256` when `GitHubApp__WebhookSecret` is configured and deduplicates using `X-GitHub-Delivery`. Do not log full payloads or secrets.
- **Kafka**: Optional for API startup; configure `Kafka__BootstrapServers` when exercising webhooks → Kafka → Worker.

## Testing and quality

CI ([`.github/workflows/ci.yml`](.github/workflows/ci.yml)) runs:

- **Backend**: `dotnet build`, `dotnet test` on the solution
- **Frontend**: `bun run lint`, `bun run format:check`, `bun run test`, then Playwright `bun run test:e2e`

**Integration tests** may start PostgreSQL via Testcontainers (needs Docker). You can point tests at an existing server with environment variable **`PRTRACKER_INTEGRATION_TEST_POSTGRES`** (connection string). See [`backend/PRTracker.IntegrationTests/Infrastructure/PostgresApiFixture.cs`](backend/PRTracker.IntegrationTests/Infrastructure/PostgresApiFixture.cs).

## Further reading

- [API inventory](docs/api-inventory.md) — routes, auth, Bruno smoke ideas
- [Validation checklist](docs/validation-checklist.md)
- [Bruno collection](bruno/prtracker-api/README.md)

## Security reminders

- Do **not** commit `.env`, keys, or webhook secrets — only the tracked [`.env.example`](.env.example) template.
- Treat GitHub webhooks as untrusted input; verify signatures and enforce idempotency (see above).

## License

This repository does **not** currently include a `LICENSE` file; usage terms are undefined until one is added.
