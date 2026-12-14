# Architecture

## Overview

The application is a statically served React SPA and a containerised ASP.NET Core (.NET 9) API backed by PostgreSQL. It is deployed to two targets from the same pipeline:

| Target | Front | API | Database | Purpose |
|---|---|---|---|---|
| AWS | S3 + CloudFront | Elastic Beanstalk (Docker) | RDS PostgreSQL | Cloud version, infrastructure in Terraform |
| Free | Vercel | Render (Docker) | Neon | Permanent demo |

## AWS

```mermaid
flowchart LR
  V[Visitor] --> CF[CloudFront]
  CF -->|"/api/*, /swagger/*<br/>(only CloudFront may reach port 80)"| EB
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
  S3D[("S3 eb-deploy")] -. "Dockerrun.aws.json" .-> EB
  SM[Secrets Manager] -. IAM role .-> EB
```

### Components

**CloudFront**
- One distribution, two origins: S3 for the front end, Elastic Beanstalk for `/api/*` and `/swagger/*`.
- A CloudFront Function returns `index.html` for SPA routes (reloading a page such as `/applications`).
- Default `*.cloudfront.net` certificate.
- Response headers policies: the front end gets the full set (Content-Security-Policy, HSTS, `X-Frame-Options`, `nosniff`, `Referrer-Policy`, `Permissions-Policy`); `/api/*` and `/swagger/*` get HSTS and `nosniff` only, since Swagger UI relies on inline scripts and JSON needs no CSP.

**S3**
- `front-static`: the React build. Private bucket, readable only by CloudFront through Origin Access Control.
- `eb-deploy`: Elastic Beanstalk deployment bundles.

**Elastic Beanstalk**
- Docker platform, `SingleInstance` mode: Elastic Beanstalk manages one EC2 instance that runs the .NET container.
- The image comes from ECR. The deployment bundle (a `.zip` containing `Dockerrun.aws.json`) goes through the `eb-deploy` bucket.
- No load balancer: one instance is enough for this project.
- Port 80 of the instance only accepts CloudFront's origin-facing addresses (AWS-managed prefix list `com.amazonaws.global.cloudfront.origin-facing`). Elastic Beanstalk's default EC2 security group, which opens ports 80 and 22 to the Internet, is disabled (`DisableDefaultEC2SecurityGroup`).

**RDS PostgreSQL**
- `db.t3.micro`, `publicly_accessible = false`, in a private subnet.
- Its security group accepts port 5432 only from the Elastic Beanstalk security group.

**Network**
- One VPC with a public subnet (Elastic Beanstalk) and a private subnet (RDS), an Internet Gateway and a route table.

**IAM**
- EC2 instance role: WebTier, read-only ECR, Secrets Manager access restricted to `myapp/prod/*`, SSM.
- Elastic Beanstalk service role.

**Secrets**
- `rds-credentials` in Secrets Manager, read by Terraform when it creates the database.
- Application secrets read by the backend at startup, through the instance's IAM role.
- Connection string injected into Elastic Beanstalk as `DATABASE_URL` (URI format), the exact name the backend reads.

**Terraform**
- State stored on S3 with locking.
- All the infrastructure above can be recreated with `terraform apply` and removed with `terraform destroy`.

### Costs

This deployment fits in the 12-month AWS free tier. When it ends, the infrastructure will be destroyed and the demo will stay on the free version. That is the point of infrastructure as code: it can be recreated identically.

## Free version

```mermaid
flowchart LR
  V[Visitor] --> VE["Vercel (front)"]
  VE -->|"/api/* relayed<br/>+ X-Origin-Verify"| RE["Render (Docker API)"] --> NE[("Neon PostgreSQL")]
```

Vercel relays `/api/*` to Render, so the browser only ever talks to the Vercel domain, as it only talks to CloudFront on AWS. The whole relay is a Vercel Routing Middleware (`frontend/app/middleware.js`). It adds a secret `X-Origin-Verify` header that Render checks, so the API refuses requests that bypass Vercel, and the visitor's IP in `X-MyUA-Client-IP`, for rate limiting. Both always replace any value sent by the browser. Request bodies (uploads up to 5 MB) go straight to Render: `skipMiddlewareRequestBody` keeps them out of the middleware and its 4 MB limit. Responses are never cached on the way (`no-store` from the API, `x-vercel-enable-rewrite-caching: 0`).

The Render backend sleeps when idle, hence a cold start of about 60 seconds on first access.

## Session and cookies: what the architecture changes

The session is a JWT stored in an HttpOnly cookie, invisible to the front end's JavaScript.

- **On AWS**, front end and API go through the same CloudFront distribution: same origin, so the cookie is sent naturally.
- **On Vercel + Render**, Vercel relays `/api/*` to Render: same origin as well. At first the front end called Render directly, so the session cookie was a third-party cookie: Safari, Brave and Chrome's private windows refused it, and logins failed there. Relaying the API made it a first-party cookie everywhere.

## Application

**Front end**
- React 18, Vite, Tailwind, Flowbite, react-router v6.
- Services never throw: each call returns `{ success: true, ... }` or the result of `fail()`, which picks the most useful message from the API response (`message`, then the first validation error, then `title`). Every call sends the session cookie (`withCredentials`).
- A single axios interceptor: a 401 clears the local session and goes back to login; a 403 is handled by its `code` (`PHASE_NOT_ACTIVE`, `DEMO_ACCOUNT`…) and never logs the user out. When the session check at startup is refused with `ACCOUNT_SUSPENDED` or `NO_ACTIVE_CONTRACT`, the user is logged out and the login page explains why.
- Login and logout are synchronised across browser tabs (`storage` event).
- Routes protected by role, and by phase for students.
- Long lists share one hook for accent-insensitive search, natural sort ("INF2" before "INF10") and pagination.

**Back end**
- ASP.NET Core (.NET 9), Entity Framework Core, AutoMapper.
- EF Core configured per environment: SQL Server locally, PostgreSQL in production.
- Errors follow one shape: `{ success: false, code, message }` for business refusals, `{ success, message, errors }` for validation.

### Applications: a state machine

Each application (one student, one program) has its own status:

```mermaid
stateDiagram-v2
  [*] --> Pending : application
  Pending --> Accepted : staff
  Pending --> Refused : staff
  Accepted --> Enrolled : student
  Accepted --> Declined : student
  Refused --> [*]
  Enrolled --> [*]
  Declined --> [*]
```

The student's "phase" (`none`, `waiting`, `choosing`, `refused`, `active`) is computed by the back end from these statuses, and decides what the front end shows.

A student may follow several programs, possibly in different faculties. Faculty and department therefore belong to the program, not to the student: the student list returns each student's programs, and filtering by faculty keeps a student when at least one of their programs matches.

### Academic sessions

Sessions follow the Québec model (Winter, Summer, Fall) without any hard-coded year. A session is identified by its name **and** its year. The back-end `SessionCalendar` computes the dates from configuration (`Sessions:*`, see [CONFIGURATION.md](CONFIGURATION.md)) in the America/Toronto time zone:

| Phase | Until | Effect |
|---|---|---|
| `NotOpen` | `RegistrationOpensMonthsBefore` months before the start | Registration not open yet |
| `Registration` | `ModificationDeadlineDays` days after the start | Add and drop courses freely |
| `Withdrawal` | `WithdrawalDeadlineRatio` of the session (60 %) | Withdraw without a failing grade |
| `Locked` | End of the session | No changes |
| `Finished` | — | Session over |

Registration refusals carry a code (`REGISTRATION_CLOSED`, `SESSION_FINISHED`, `SCHEDULE_CONFLICT`, `MAX_COURSES_REACHED`…) that the front end turns into a clear message. Staff can register a student late in any session that is not finished. Planning screens show one session at a time.

### Employee access: derived from contracts

An employee's access and role are not stored on the person: they come from their contracts.

```mermaid
flowchart TD
  L[Login or session check] --> S{Suspended?}
  S -->|yes| R1["403 ACCOUNT_SUSPENDED"]
  S -->|no| A{Admin?}
  A -->|yes| OK["Access, role Admin"]
  A -->|no| C{"Contract in progress,<br/>or ended less than 30 days ago?"}
  C -->|no| R2["403 NO_ACTIVE_CONTRACT"]
  C -->|yes| OK2["Access, role granted by the contract's job posting"]
```

- Each job posting grants a role (`Professor`, `Director`, `Secretary`, `Cashier`, never `Admin`). The role is computed at login, so a new contract takes effect at the next session check.
- Only one contract can be in progress at a time (`409 CONTRACT_OVERLAP`).
- After a contract ends, access is kept for a 30-day grace period ("end of contract" status).
- The administrator is an institutional account: no contract, and it cannot be suspended.
- Suspension replaces the old validation flag: an account is active unless someone suspends it.

### Security

- **Data ownership**: a student can only read their own data (bills, report cards, courses, profile, files); refused with `403 NOT_OWNER`.
- **Policies**: `ActiveStudent` (student portal only once a program is accepted, `403 PHASE_NOT_ACTIVE`) and `NotDemo` (demo accounts are read-only, `403 DEMO_ACCOUNT`).
- **Rate limiting** by IP, with a `429 RATE_LIMITED` response: 10 requests per minute on authentication, 30 on demo login, 5 per 10 minutes on public sign-up.
- **Files**: admission documents are never served as static files. They go through an authenticated `/view` route, with sanitised names, an extension whitelist and a 5 MB limit.
- **Profiles**: identity fields (name, birth date, legal status…) are corrected by staff only; an employee's profile is edited by the administrator only. The permanent code and employee code never change; the professional email follows a name correction and stays unique.
- **Passwords**: password policy, random initial password, single-use reset token bound to the account type.
- **Security headers**: the same policy is sent by Vercel (`frontend/app/vercel.json`) and by CloudFront (Terraform). Both versions relay the API under their own domain (`/api`), so `connect-src` is `'self'` everywhere, plus GoatCounter. The API itself adds HSTS and `nosniff`, for the free version where nothing sits in front of it.
- **Third-party script**: GoatCounter is loaded in a fixed version with Subresource Integrity, so it cannot change on our pages, the login page included.
- **Client IP behind proxies**: on AWS, `X-Forwarded-For` is read from the right with `ForwardedHeaders__ForwardLimit = 2` (CloudFront then nginx), which is only safe because the instance cannot be reached without CloudFront. On the free version, Vercel keeps the `X-Forwarded-For` sent by the visitor, so no limit gives the real IP: a Vercel middleware sends it in `X-MyUA-Client-IP` instead, and the API reads that header only when `ClientIp__Header` and `OriginVerify__Secret` are both set (Render only accepts Vercel's requests).
