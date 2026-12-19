# MyUA Academia

> *La version française de ce document est disponible ici : [README.fr.md](README.fr.md).*

A **multi-target CI/CD and infrastructure-as-code project**, built around a multi-role academic management platform (students, professors, staff). It is continuously deployed to two targets: an **AWS infrastructure described in Terraform** and a **free tier on Vercel + Render + Neon**.

<p align="center">
  <a href="https://my-ua-academia.vercel.app" target="_blank">
    <img alt="MyUA Academia preview" src="./frontend/app/src/assets/img/apercu.png" width="800">
  </a>
</p>

<p align="center">
  <!-- DevOps & Cloud -->
  <img src="https://img.shields.io/badge/GitHub%20Actions-2088FF?style=for-the-badge&logo=githubactions&logoColor=white" />
  <img src="https://img.shields.io/badge/Terraform-844FBA?style=for-the-badge&logo=terraform&logoColor=white" />
  <img src="https://img.shields.io/badge/AWS-232F3E?style=for-the-badge&logo=amazonwebservices&logoColor=white" />
  <img src="https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white" />
  <br/>
  <!-- Backend -->
  <img src="https://img.shields.io/badge/.NET%209-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" />
  <img src="https://img.shields.io/badge/EF%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
  <img src="https://img.shields.io/badge/PostgreSQL-4169E1?style=for-the-badge&logo=postgresql&logoColor=white" />
  <br/>
  <!-- Frontend -->
  <img src="https://img.shields.io/badge/React%2018-20232A?style=for-the-badge&logo=react&logoColor=61DAFB" />
  <img src="https://img.shields.io/badge/Vite-646CFF?style=for-the-badge&logo=vite&logoColor=white" />
  <img src="https://img.shields.io/badge/Tailwind-06B6D4?style=for-the-badge&logo=tailwindcss&logoColor=white" />
</p>

## 🚀 Demo

**https://my-ua-academia.vercel.app**

No account needed: on the login pages, one click signs you in with a demo account (administrator, director, secretary, professor or student). Demo accounts cannot change the catalogue or accounts, and only work on demo students ([details](#-security-model)).

> [!NOTE]
> The free backend (Render) sleeps when idle: the first load can take about 60 seconds.

> [!NOTE]
> The user interface is in French, like the Québec universities it is modelled on.

## At a glance

- **Multi-target CI/CD**: GitHub Actions runs unit tests on every push and four parallel test jobs on every PR: back-end tests with mocked repositories, back-end tests on a real PostgreSQL (Testcontainers), E2E tests with a mocked API, and full-stack E2E tests on the real front, API and database. `main` is deployed to both AWS and Vercel/Render only when all four are green.
- **AWS infrastructure as code**: public/private VPC, CloudFront, Elastic Beanstalk (Docker), private RDS PostgreSQL, Secrets Manager, all described in Terraform.
- **Full-stack application**: React + ASP.NET Core, five roles, an application workflow built on a state machine, Québec-style academic sessions, employee access derived from contracts, session in an HttpOnly cookie.

## 🏗️ Architecture

### AWS

```mermaid
flowchart LR
  V[Visitor] --> CF[CloudFront]
  CF -->|"/api/*, /swagger/*"| EB
  CF -->|"everything else (OAC)"| S3F[("S3 front-static")]
  subgraph VPC
    subgraph PUB[Public subnet]
      EB["Elastic Beanstalk<br/>EC2 + Docker .NET"]
    end
    subgraph PRIV[Private subnet]
      RDS[("RDS PostgreSQL")]
    end
  end
  EB -->|"5432, SG to SG"| RDS
  ECR[ECR] -. image .-> EB
  SM[Secrets Manager] -. IAM role .-> EB
```

A single CloudFront distribution serves both the front end (private S3) and the API (Elastic Beanstalk). They share one origin, which keeps the session cookie simple. The database is not exposed to the Internet.

This deployment runs on the 12-month AWS free tier. The infrastructure is reproducible with `terraform apply` and will be destroyed at the end of that period to avoid costs.

### Free tier

```mermaid
flowchart LR
  V[Visitor] --> VE["Vercel (front)"] --> RE["Render (Docker API)"] --> NE[("Neon PostgreSQL")]
```

Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## 🔄 CI/CD

| Trigger | Workflow | Steps |
|---|---|---|
| Push to `feature/**`, `fix/**` | `ci-frontend.yml` | Lint (ESLint) → unit and component tests (Vitest) |
| Push to `feature/**`, `fix/**` | `ci-backend.yml` | Format check → build → unit tests (.NET) |
| PR to `develop` / `main` | `integration-e2e.yml` | Four parallel jobs: controller tests (.NET, mocked repositories), database tests (.NET, real PostgreSQL), E2E tests with a mocked API (Playwright), full-stack E2E tests (Playwright) |
| Push to `main` | `deploy-actions.yml` | Deploy to AWS and to Vercel/Render |

| Service | Target | Method |
|---|---|---|
| Frontend | AWS | Vite build → `s3 sync` → CloudFront invalidation |
| Frontend | Vercel | `amondnet/vercel-action` |
| Backend | AWS | Docker image → ECR → `Dockerrun.aws.json` on S3 → new Elastic Beanstalk version |
| Backend | Render | Deploy hook (Docker build on Render) |

- Tests by level: unit tests on every push, database and E2E tests on PRs, deployment only from `main`.
- On `main`, the deployment starts only when the four test jobs of `integration-e2e.yml` are green.
- Merging is blocked when checks fail.
- Docker images are tagged with the commit SHA.
- Secrets live in GitHub Secrets and AWS Secrets Manager, never in the repository.
- Reusable deployment workflow (`workflow_call`).
- Conventional Commits (`type(scope): description`), one topic per commit.

Details: [docs/DEVOPS.md](docs/DEVOPS.md)

## ✅ Tests

Coverage focuses on critical business rules, across the three levels of the test pyramid.

| Level | Front (React) | Back (.NET 9) |
|---|---|---|
| Unit | Vitest: sessions and registration phases, planning and time-slot overlaps, search/sort/pagination hook, phone numbers, birth dates, passwords, fees, service error handling, cross-tab session sync | xUnit, Moq, FluentAssertions: session calendar, application state machine and rules, employment rules (contracts, grace period), password policy, report cards, codes and emails, JWT |
| Component / API | Vitest + Testing Library: admission, login, applications, course registration, profiles, student and employee lists, contract assignment, planning, protected routes | `WebApplicationFactory`: controllers (auth, users, employees, contracts, programs, courses, applications), `ActiveStudent` and `NotDemo` policies, demo-account scope, data-owner checks, secure file access |
| Database (real PostgreSQL) | — | xUnit + Testcontainers on a PostgreSQL 18 created empty: EF migrations and seed, readable stored enum values, unique constraints, repositories, API smoke tests with a real demo login. No mocks |
| E2E, mocked API | Playwright, front side: admission (with and without a program), login, demo, logout (API mocked with `page.route()`) | — |
| E2E, full stack | Playwright on the real front, the real API and a real PostgreSQL started empty in CI: demo login per role, admission, application → staff decision → student response, course registration and generated bill, bill payment, `403 DEMO_ACCOUNT` refusal. No `page.route()`, real `SESSION_ID` cookie | — |

> The mocked E2E tests are fast and check the screens alone. The database and full-stack tests check what mocks cannot: that the migrations apply to an empty database, that the stored values can be read back, and that the front, the API and the database work together. They run on every PR, in parallel, and a failure blocks the deployment. Details of the full-stack suite: [frontend/app/e2e-fullstack/README.md](frontend/app/e2e-fullstack/README.md).

```bash
npm run test:run   # front, Vitest
npm run test:e2e             # front, Playwright (API mocked)
npm run test:e2e:fullstack   # front, Playwright on the real API and PostgreSQL (setup: e2e-fullstack/README.md)
dotnet test                  # back (the real-PostgreSQL tests in tests/Databases need Docker)
./runtests.sh                # lint, tests and builds; the full-stack E2E suite runs in CI only
```

## ✨ Features

**Public**
- Home page with programs by level, how admission works, demo access.
- Multi-step admission, with 0 to 3 programs and a $120 application fee per program (simulated payment).
- Confirmation with the permanent code, which is the login ID.

**Student**
- "My applications": status of each program (pending, admitted, refused, enrolled, declined), answer each admission, apply again.
- Access to the student portal as soon as a program is accepted.
- Course registration by session and year, with a clear message for each refusal (schedule conflict, 5 courses per session, registration closed…); course drop.
- Bills per session and payment, report card, progress, timetable.
- Profile: contact details and password (identity fields are corrected by staff).

**Professor**
- Courses of the session, students per course, grade entry, timetable for the current session, room availability.

**Staff** (administrator, director, secretary)
- Dashboard with the applications to review.
- Student list filtered by application status, faculty and department; one decision per application (accept or refuse, with a reason).
- Student file: programs in progress, attached documents (secure preview), identity corrections.
- Programs by level, courses, sections, rooms; staff and room planning, one session at a time.
- Late course registration by staff, copying sections from one session to another.
- Employees: list with status (on duty, end of contract, off duty, suspended), suspension, job postings whose contract grants the role, contract assignment, professor assignment to courses.
- Search, natural sort and pagination on long lists.

**Cross-cutting**
- JWT session in an HttpOnly cookie, revalidated when the app loads and synchronised across browser tabs.
- Routes protected by role and, for students, by application phase.
- A single axios interceptor: expired session, access refusals and session end (suspension, end of contract) handled in one place. A 403 never logs the user out.
- Demo login without any credentials on the front end.
- IP-based rate limiting on login, demo and sign-up.
- International phone input, stored as E.164.
- Cookieless visit statistics (GoatCounter), with identifiers removed from page paths.

## 🔒 Security model

Every rule below is enforced by the API on each request; the front end only mirrors it.

**Session**
- JWT signed by the API, kept in an `HttpOnly`, `Secure` cookie (`SESSION_ID`, 2 hours): front-end JavaScript never reads it.
- CORS limited to the front-end origin.
- Passwords hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2, random salt per password), 10 characters minimum.
- IP rate limiting: login and password reset 10 requests/min, demo login 30/min, sign-up 5 per 10 min.

**Authorization**

| Check | Refusal |
|---|---|
| Role of the route | `403 FORBIDDEN_ROLE` |
| A student only reads or changes their own data | `403 NOT_OWNER` |
| Student portal routes need an accepted application | `403 PHASE_NOT_ACTIVE` |
| Employee access comes from the current contract, checked at login and when the app loads | `403 ACCOUNT_SUSPENDED`, `403 NO_ACTIVE_CONTRACT` |

Every refusal has the same shape, `{ success: false, code, message }`, so the front end handles all of them in a single interceptor.

**Demo accounts**

Demo accounts are shared by every visitor, so no visitor may break the demo for the next one.

| Area | Demo account |
|---|---|
| Catalogue: rooms, sessions, courses, programs, job postings | Read-only |
| Accounts and access: create an employee, assign or end a contract, suspend, delete a student, change a password | Refused |
| Academic work: applications, course registration, bills and payments, grades, student profile | Allowed on demo students only |

Refusals answer `403 DEMO_ACCOUNT`. Both lists are tested route by route (`DemoReadOnlyRoutesTests`, `DemoScopedRoutesTests`).

**Passwords**
- "Forgot password" asks for the code and the personal email, then issues a signed 10-minute token in an `HttpOnly` cookie. It is refused for demo accounts and for the administrator account.
- The administrator password is set from configuration when the API starts ([docs/CONFIGURATION.md](docs/CONFIGURATION.md)).

**Files and secrets**
- Admission documents are served only to their owner or to staff, with the file name sanitised and an allow-list of file types.
- No secret in the repository: local `.env`, GitHub Secrets, AWS Secrets Manager. Uploaded files and Terraform variable files are ignored by Git.

**Network and browser**
- HTTPS only: HTTP is redirected, and `Strict-Transport-Security` (one year) tells browsers never to try HTTP again.
- A Content-Security-Policy lists the only sources the pages may load: our own scripts, the analytics script and the API. An injected script could neither run nor send data elsewhere. Pages cannot be framed (`frame-ancestors 'none'`).
- The analytics script is pinned to a fixed version with Subresource Integrity: the browser refuses it if one byte changes.
- On AWS, the API instance only accepts traffic from CloudFront (AWS-managed prefix list, Elastic Beanstalk's default security group disabled): it cannot be reached directly, in plain HTTP or around the security headers.
- Behind a proxy, the client IP used for rate limiting is read from the right of `X-Forwarded-For`, with exactly as many entries as there are proxies (1 on Render, 2 on AWS), so a client cannot choose it.

**Known gaps**
- A suspension or the end of a contract applies at the next login or app load: a session already open keeps its token until it expires (2 hours at most).
- "Forgot password" does not send an email yet: the code and the personal email are the only proof.

## ⚙️ Running locally

### With Docker (recommended)

```bash
git clone https://github.com/TesoroGild/MyUAAcademia
cd MyUAAcademia
cp .env.example .env   # then fill in the values
docker-compose up --build
```

- Frontend: http://localhost:3000
- API: http://localhost:5000
- Database: localhost:5432

```bash
docker-compose down      # stop the containers
docker-compose down -v   # stop and remove the volumes (resets the database)
```

### Without Docker

Requirements: [Node.js](https://nodejs.org/) 18+, [.NET 9 SDK](https://dotnet.microsoft.com/download), PostgreSQL or SQL Server running locally.

```bash
# Frontend
cd MyUAAcademia/frontend/app
npm install
npm run dev
```

Backend: open the backend folder in Visual Studio, set the connection string, then run the project.

Environment variables: [docs/CONFIGURATION.md](docs/CONFIGURATION.md)

## ⚠️ Known limitations

- Payment is simulated: no card is charged.
- The account is created before payment, so unpaid applications are possible.
- Emails are not sent yet.
- Room double-booking is checked by the front end only, not yet by the API.
- The secretary role currently has the director's rights; its own rules are not defined yet.

## 🧭 Roadmap

**DevOps and cloud**
- [ ] Kubernetes (local cluster, EKS as an option)
- [ ] Observability: centralised logs and alerts (CloudWatch), metrics and dashboards (Prometheus, Grafana)
- [x] Integration tests on a real PostgreSQL database (back-end tests and full-stack E2E tests, in CI)
- [ ] Custom domain and HTTPS certificate (Route 53, ACM)

**Application**
- [ ] Emails (built-in demo inbox, then a real provider), including password reset through a link
- [ ] Secretary role
- [ ] Professor space: class lists for their own courses, room booking (demo interface)
- [ ] Online payment (test mode)

## 📚 Further reading

- [Architecture](docs/ARCHITECTURE.md)
- [DevOps](docs/DEVOPS.md)
- [Technical challenges and decisions](docs/DECISIONS.md)
- [Configuration](docs/CONFIGURATION.md)
