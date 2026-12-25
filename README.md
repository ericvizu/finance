# Finance

[![License](https://img.shields.io/badge/license-AGPL--3.0-blue)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10-purple)]()
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-18-blue)]()
[![Docker](https://img.shields.io/badge/Docker-enabled-2496ED)]()

Personal project created to improve and refine skills in:

- Software development
- Software architecture
- Git
- Docker
- Backend and frontend development

## What it does

A personal finance app with a web interface (in Portuguese) and a Telegram bot:

- quick entry from a single line of text (`35,90 mercado nubank`), shortcuts, tags and purchases split by category
- credit cards with invoices, installments and refunds
- balances with other people: who paid for what, and the monthly settlement
- salary with payslips, and recurring incomes, expenses and transfers
- savings goals, year view with projection, and spreadsheet import

How to use it, task by task: **[MANUAL.md](MANUAL.md)** (user manual, in Portuguese).

## Tech Stack

- ASP.NET Core Web API (.NET 10)
- Entity Framework Core + PostgreSQL
- JWT authentication
- React + Vite + TypeScript (frontend)
- Telegram bot (optional)
- Docker Compose (PostgreSQL + Adminer; optionally API + frontend)
- xUnit + NSubstitute (unit tests)
- Bruno (API requests and tests)

## Project Structure

```text
backend/Finance/
├── compose.yaml          # PostgreSQL + Adminer (+ API and frontend with --profile full)
├── .env.example          # database credentials and JWT secret template
├── Finance/              # ASP.NET Core Web API
├── Finance.Tests/        # unit tests
└── api-requests/Finance/ # Bruno collection
frontend/                 # React app (see frontend/README.md)
scripts/                  # database backup (PowerShell)
MANUAL.md                 # user manual (in Portuguese)
```

The planned work is tracked in [ROADMAP.md](ROADMAP.md).

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

Clone the repository and enter the backend folder:

```bash
git clone https://github.com/ericvizu/finance.git
cd finance/backend/Finance
```

All commands below run from `backend/Finance`.

There are two ways to run the project:

| Mode | Command | What runs in Docker | Use it for |
|---|---|---|---|
| **Development** | `docker compose up -d` | PostgreSQL + Adminer | Coding: API and frontend run locally and reload on changes (steps 1–4 below) |
| **All-in-one** | `docker compose --profile full up -d --build` | PostgreSQL + Adminer + API + frontend | Just using the app, no .NET or Node needed |

### All-in-one

Only Docker is required. Create your `.env` from the template and set strong values for `POSTGRES_PASSWORD` and `JWT_SECRET` (the file explains how to generate one):

```bash
cp .env.example .env
docker compose --profile full up -d --build
```

- Frontend: http://localhost:3000
- API: http://localhost:5000
- Adminer: http://localhost:8080

The API waits for the database to be healthy and applies pending migrations on startup. Secrets come from `.env` (user-secrets are not used in the container). Stop everything with `docker compose --profile full down` (data stays in the `pgdata` volume).

> The API address is baked into the frontend at build time (the `VITE_API_URL` build arg in `compose.yaml`). If you change it, rebuild with `--build`.

### Releases and rollback

Each release is a set of three things made at the same moment, so the code and the data always go back together:

- a Git tag (`v1.0.0`), with the same version in `frontend/package.json` and `Finance.csproj` (shown at the bottom of the sidebar);
- a database backup labelled with the version: `.\scripts\backup-db.ps1 -Force -Label v1.0.0`;
- Docker images tagged with the version, built with `FINANCE_VERSION` set:

```powershell
$env:FINANCE_VERSION = '1.0.0'; docker compose up -d --build api web
```

Run these in `backend/Finance`. To roll back to a release (everything entered after its backup is lost):

```powershell
# 1. Database: put back the release backup (wipes what is in finance_db)
docker cp ..\..\..\finance-backups\finance-AAAA-MM-DD_HHmm-v1.0.0.dump finance-db-1:/tmp/restore.dump
docker exec finance-db-1 sh -c 'pg_restore -U $POSTGRES_USER -d $POSTGRES_DB --clean --if-exists /tmp/restore.dump'
# 2. App: run the release images as they were, without building
$env:FINANCE_VERSION = '1.0.0'; docker compose up -d --no-build api web
```

Take a backup right before restoring, so the rollback can be undone too. The code of a release is `git checkout v1.0.0` (or `git switch -c <branch> v1.0.0` to work on it).

### 1. Database

Create your `.env` from the template and set a strong `POSTGRES_PASSWORD`:

```bash
cp .env.example .env
```

Start PostgreSQL and Adminer:

```bash
docker compose up -d
```

- PostgreSQL: `localhost:5432`
- Adminer (web database viewer): http://localhost:8080
  - System: **PostgreSQL**, Server: **`db`**, user/password/database: the values from `.env`

> PostgreSQL only reads `POSTGRES_PASSWORD` when the volume is created. To change it later, run `ALTER USER` inside the container or recreate the volume with `docker compose down -v` (this deletes all data).

### 2. Secrets

The API reads its secrets from [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) (stored outside the repository) and fails on startup if they are missing.

Generate a JWT secret (PowerShell):

```powershell
$bytes = New-Object byte[] 64; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
dotnet user-secrets set "JwtSettings:Secret" ([Convert]::ToBase64String($bytes)) --project Finance
```

Or with bash:

```bash
dotnet user-secrets set "JwtSettings:Secret" "$(openssl rand -base64 64)" --project Finance
```

Set the connection string, using the password from `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=finance_db;Username=finance_user;Password=<POSTGRES_PASSWORD>" --project Finance
```

Outside Development (e.g. a container), use the environment variables `JwtSettings__Secret` and `ConnectionStrings__DefaultConnection` instead.

### 3. Migrations

```bash
dotnet ef database update --project Finance
```

### 4. Running the API

```bash
dotnet run --project Finance --launch-profile http
```

- API: http://localhost:5285 (the `https` profile also listens on https://localhost:7012)
- Swagger UI: http://localhost:5285/swagger
  - Call `POST /api/User/login`, then click **Authorize** and paste the token

The allowed frontend origins (CORS) are configured in `Finance/appsettings.json` under `Cors:AllowedOrigins` (default: `http://localhost:5173`).

### Telegram (optional)

The API can keep the month's summary pinned in a Telegram chat (remaining, fixed expenses still to come, invoices,
balances) and edit it a few minutes after each change. It also saves entries sent as text, after a confirmation, and
answers `/resumo`, `/mes`, `/marcadores` and `/atalhos`. It listens to the bot with long polling, so it needs no public
address, but it only works while the API is running. Without a token the app works as usual and the Telegram screen
says no bot is configured.

Use **one bot per API** (one for the real app, one for dev): two APIs can't read the same bot at the same time.

1. In Telegram, talk to [@BotFather](https://t.me/BotFather): `/newbot`, pick a name and a username ending in
   `bot`. It answers with the token. Do it twice (e.g. `MeuFinanceBot` and `MeuFinanceDevBot`).
2. Real app (Docker): in `backend/Finance/.env` set `TELEGRAM_BOT_TOKEN` and `TELEGRAM_BOT_USERNAME` (without the
   `@`), then `docker compose up -d api`.
3. Dev API: from `backend/Finance`, in your own terminal:

   ```powershell
   dotnet user-secrets set "Telegram:BotToken" "<dev bot token>" --project Finance
   dotnet user-secrets set "Telegram:BotUsername" "<dev bot username>" --project Finance
   ```

   Restart the API: its log says `Telegram on: listening to the bot`.
4. In the app, **Configurações › Telegram › Gerar link**, open the link on the phone and tap **Iniciar**. The bot
   pins the summary in that chat. Any other chat that writes to the bot gets "não está ligado".

Other settings (`Telegram` section, with defaults): `RefreshDelayMinutes` (5, minutes after the last change before
the pinned summary is edited), `LinkCodeMinutes` (10), `PollTimeoutSeconds` (25).

### Authentication

| Endpoint | What it does |
|---|---|
| `POST /api/User/login` | Returns `{ token, expiresAt }` (access token, 15 min) and sets the refresh token (7 days) in an `httpOnly` cookie |
| `POST /api/User/refresh` | Uses the cookie to issue a new access token; the refresh token is rotated on every use |
| `POST /api/User/logout` | Revokes the refresh token and removes the cookie |

- Send the access token as `Authorization: Bearer <token>`; when it expires (401), call `/refresh` and retry.
- The refresh token is never in the response body, so JavaScript can't read it. A browser frontend must call the API with `credentials: "include"` for the cookie to be sent.
- Reusing an already rotated refresh token revokes all sessions of the user (it indicates the token was stolen).
- Lifetimes are configured in `JwtSettings` (`ExpirationInMinutes`, `RefreshTokenExpirationInDays`).

## Testing

### Unit tests

```bash
dotnet test
```

### API requests (Bruno)

Open the collection at `backend/Finance/api-requests/Finance` in [Bruno](https://www.usebruno.com/) and create an environment with:

| Variable | Value |
|---|---|
| `baseUrl` | `http://localhost:5285` |

The other variables are filled automatically: **Login** saves `token` and `idUser`, and each **Create** request saves its id (`idAccount`, `idCategory`, `idIncomeCategory`, `idSalary`, `idExpense`, `idIncome`).

Every request has tests, so the whole collection can be run with the **Collection Runner** (right-click the collection → **Run**) with the API running.

## License

This project is licensed under the GNU Affero General Public License v3.0 (AGPL-3.0).

This means you can freely use, modify, and distribute this software, but any modifications — including when used as a network service (SaaS) — must also be released under the AGPL-3.0.
