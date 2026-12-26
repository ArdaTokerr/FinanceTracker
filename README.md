# 💰 FinanceTracker API

[![CI](https://github.com/ArdaTokerr/FinanceTracker/actions/workflows/ci.yml/badge.svg)](https://github.com/ArdaTokerr/FinanceTracker/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-ready-2496ED?logo=docker&logoColor=white)

A personal finance tracking REST API built with **ASP.NET Core 10** following **Clean Architecture** principles.
Users can record income and expenses, organize them into categories, set monthly budgets, get spending reports and export their data to CSV.

![Swagger UI](docs/swagger.png)

---

## ✨ Features

- **JWT authentication** – register / login, passwords hashed with PBKDF2 (ASP.NET Core Identity hasher)
- **Categories** – income & expense categories; 7 default categories are created for every new user
- **Transactions** – CRUD with **pagination, filtering** (date range, category, type, text search) and **sorting**
- **Monthly budgets** – per-category spending limits with live status: `OnTrack` → `Warning` (≥80%) → `Exceeded` (>100%)
- **Reports**
  - Monthly summary: income, expense, net, savings rate, change vs. previous month
  - Breakdown by category with percentages
  - N-month trend (months without transactions are filled with zero – chart-ready)
- **CSV export** – Excel-friendly (UTF-8 BOM, `tr-TR` formatting)
- **Data isolation** – every query is scoped to the authenticated user
- **Consistent error responses** – RFC 7807 `ProblemDetails` via a global exception handler
- **Dockerized** – API + PostgreSQL with a single command, migrations applied automatically

## 🛠 Tech Stack

| Area | Technology |
|---|---|
| Framework | ASP.NET Core 10 (Web API, Controllers) |
| Database | PostgreSQL 17, Entity Framework Core 10 (Npgsql) |
| Auth | JWT Bearer, ASP.NET Core Identity `PasswordHasher` |
| Validation | FluentValidation |
| Export | CsvHelper |
| API docs | OpenAPI + Swagger UI |
| Testing | xUnit, Moq |
| DevOps | Docker, Docker Compose, GitHub Actions |

## 🏛 Architecture

The solution follows Clean Architecture: dependencies point **inwards only**. The Domain knows nothing about databases or HTTP, and the Application layer depends on abstractions (interfaces) that Infrastructure implements.

```mermaid
flowchart LR
    API["<b>API</b><br/>Controllers, Middleware,<br/>Auth setup"] --> APP
    API --> INFRA
    INFRA["<b>Infrastructure</b><br/>EF Core, Repositories,<br/>JWT, Password hashing, CSV"] --> APP
    APP["<b>Application</b><br/>Services, DTOs, Validators,<br/>Interfaces"] --> DOMAIN
    DOMAIN["<b>Domain</b><br/>Entities, Enums"]
```

```
FinanceTracker/
├── FinanceTracker/                     # API layer (startup project)
│   ├── Controllers/
│   ├── Extensions/                     # JWT auth, OpenAPI security scheme
│   ├── Middleware/                     # Global exception handler
│   └── Services/                       # CurrentUserService (reads user id from JWT)
├── FinanceTracker.Application/         # Business logic
│   ├── Auth/  Budgets/  Categories/  Export/  Reports/  Transactions/
│   └── Common/                         # Interfaces, exceptions, PagedResult
├── FinanceTracker.Domain/              # Entities & enums (no dependencies)
├── FinanceTracker.Infrastructure/      # EF Core, repositories, JWT, CSV
├── FinanceTracker.Application.Tests/   # Unit tests
├── Dockerfile
└── compose.yaml
```

## 🚀 Getting Started

### Option 1 – Docker (recommended)

Requires only [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
git clone https://github.com/ArdaTokerr/FinanceTracker.git
cd FinanceTracker

# Create your environment file and fill in the values
cp .env.example .env        # Windows PowerShell: copy .env.example .env

docker compose up -d --build
```

Open **http://localhost:8080/swagger**. Database migrations are applied automatically on startup.

`.env` values:

| Variable | Description |
|---|---|
| `POSTGRES_PASSWORD` | Password for the PostgreSQL container |
| `JWT_SECRET` | Token signing key – **at least 32 characters**, random |

### Option 2 – Run locally

Requires [.NET 10 SDK](https://dotnet.microsoft.com/download) and a running PostgreSQL instance.

```bash
# Secrets are stored outside the repository with User Secrets
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=financetracker;Username=postgres;Password=YOUR_PASSWORD" --project FinanceTracker
dotnet user-secrets set "Jwt:Secret" "YOUR_RANDOM_SECRET_AT_LEAST_32_CHARS" --project FinanceTracker

dotnet tool install --global dotnet-ef
dotnet ef database update -p FinanceTracker.Infrastructure -s FinanceTracker

dotnet run --project FinanceTracker
```

### Trying the API

1. `POST /api/auth/register` → create a user
2. `POST /api/auth/login` → copy the `accessToken` from the response
3. In Swagger click **Authorize** and paste the token
4. All other endpoints are now available

A ready-to-use request collection is also included in [`FinanceTracker/FinanceTracker.http`](FinanceTracker/FinanceTracker.http) (Visual Studio / VS Code REST Client).

## 📚 API Endpoints

All endpoints except register and login require a `Bearer` token.

| Method | Endpoint | Description |
|---|---|---|
| **Auth** | | |
| `POST` | `/api/auth/register` | Register and receive a token |
| `POST` | `/api/auth/login` | Log in and receive a token |
| `GET` | `/api/auth/me` | Current user info |
| **Categories** | | |
| `GET` | `/api/categories` | List categories |
| `GET` | `/api/categories/{id}` | Get a category |
| `POST` | `/api/categories` | Create a category |
| `PUT` | `/api/categories/{id}` | Update name / color |
| `DELETE` | `/api/categories/{id}` | Delete (blocked if it has transactions) |
| **Transactions** | | |
| `GET` | `/api/transactions` | Paged list – `page`, `pageSize`, `from`, `to`, `categoryId`, `type`, `search`, `sortBy`, `descending` |
| `GET` | `/api/transactions/{id}` | Get a transaction |
| `POST` | `/api/transactions` | Create (type is derived from the category) |
| `PUT` | `/api/transactions/{id}` | Update |
| `DELETE` | `/api/transactions/{id}` | Delete |
| **Budgets** | | |
| `GET` | `/api/budgets?year=&month=` | Budgets with spent / remaining / status |
| `GET` | `/api/budgets/alerts` | This month's budgets above 80% |
| `POST` | `/api/budgets` | Create a budget (expense categories only) |
| `PUT` | `/api/budgets/{id}` | Update the limit |
| `DELETE` | `/api/budgets/{id}` | Delete |
| **Reports** | | |
| `GET` | `/api/reports/monthly-summary?year=&month=` | Income, expense, net, savings rate, change vs. last month |
| `GET` | `/api/reports/by-category?from=&to=&type=` | Totals and percentages per category |
| `GET` | `/api/reports/trend?months=6` | Monthly income / expense trend |
| **Export** | | |
| `GET` | `/api/export/transactions?from=&to=` | Download transactions as CSV |

## 🧪 Tests

```bash
dotnet test
```

40 unit tests cover the Application layer. Repositories and external services are mocked with **Moq**, so the tests run in milliseconds without a database. Tests run automatically on every push via **GitHub Actions**.

Covered scenarios include: validation rules, ownership checks, duplicate detection, budget status boundary values (80% / 100%), report calculations (savings rate, percentage change, filling empty months), password hashing and login error handling.

## 💡 Design Decisions

- **Transaction type is derived from the category**, not sent by the client – an "Income" transaction in an expense category is impossible by design.
- **Secure by default** – a global `AuthorizeFilter` protects every endpoint; public ones are explicitly marked with `[AllowAnonymous]`.
- **Ownership by query** – records are always filtered by `UserId`; accessing someone else's record returns `404`, not `403`, so its existence is not revealed.
- **Aggregation in the database** – reports use LINQ `GroupBy` / `Sum`, translated to a single SQL `GROUP BY` query. Budget spending is fetched for all categories in one query (avoiding the N+1 problem).
- **Budget spending is calculated, not stored** – it can never get out of sync with the transactions.
- **Same error for unknown email and wrong password** – prevents user enumeration.
- **`decimal` for money, `DateOnly` for dates** – no rounding errors, no time-zone issues.
- **Secrets never in the repository** – User Secrets locally, environment variables in Docker.

## 🗺 Roadmap

- [ ] Refresh tokens
- [ ] Recurring transactions (rent, subscriptions)
- [ ] Integration tests with Testcontainers
- [ ] Multi-currency support
- [ ] Frontend dashboard

---

Developed by **[Arda Toker](https://github.com/ArdaTokerr)**
