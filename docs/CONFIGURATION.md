# Configuration

Sensitive values are never committed. Locally, they go into a `.env` file at the repository root (template: `.env.example`). On AWS, they live in Secrets Manager. In the pipeline, they live in GitHub Secrets.

## Frontend (`frontend/app/.env`)

| Variable | Description |
|---|---|
| `VITE_API_URL` | API base URL, for example `http://localhost:5000/api` locally. On Vercel and AWS it is `/api`: the API is served from the same origin as the front end (Vercel relays `/api/*` to Render, CloudFront to Elastic Beanstalk). |
| `VITE_PORT` | Development server port, for example `8080` (defaults to `5173`) |
| `VITE_GOATCOUNTER_CODE` | GoatCounter site code for cookieless visit statistics, for example `myua-demo`. Production builds only; when unset, nothing is loaded. Use one code per deployment (Vercel, AWS) so their numbers stay apart. |

Visit statistics never contain personal data: the query string is dropped and any path segment that looks like an identifier (permanent code, employee code, course code) is sent as `:id`.

## Backend (`appsettings.json` or environment variables)

| Variable | Description |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` (SQL Server) or `Production` (PostgreSQL) |
| `PORT` | Port the API listens on in the container |
| `DefaultConnection` | Local connection string |
| `DATABASE_URL` | Database URL in URI format: Neon (free version) or RDS (injected into Elastic Beanstalk) |
| `FRONTEND_URL` | Front-end URL, for CORS |
| `Key` | JWT signing secret |
| `Issuer` | JWT issuer |
| `ResetKey` | Password reset signing secret |
| `ResetIssuer` | Password reset issuer |
| `AWS_SECRETS_ENABLED` | `true` to load application secrets from AWS Secrets Manager at startup |
| `ForwardedHeaders__ForwardLimit` | Number of proxies in front of the API, used to read the visitor's real IP from `X-Forwarded-For` (rate limiting). `1` by default (Render), `2` on AWS (CloudFront, then the Elastic Beanstalk nginx). Too low shares the limit between visitors; too high lets a visitor choose their own IP. |
| `Database__MigrateOnStartup` | `true` to apply EF migrations and the seed at startup in the `Testing` environment, which skips them by default. Used by the full-stack CI job (real API on an empty PostgreSQL). Has no effect in other environments, which always migrate. |
| `Seed__E2EAccounts` | `true` to create the real (non-demo) admin account `E2E-ADM-001` at startup, for full-stack E2E tests that must build the catalogue. **Only honoured in the `Testing` environment**: ignored (with a warning) everywhere else, including production. |
| `Seed__E2EAdminPassword` | Password of `E2E-ADM-001`, required when `Seed__E2EAccounts` is `true` (password policy applies; the API refuses to start otherwise). Keep it in a CI secret. |
| `ClientIp__Header` | Name of the header that carries the visitor's IP, set by the Vercel relay (`X-MyUA-Client-IP`). Behind Vercel, `X-Forwarded-For` cannot identify the visitor. Ignored unless `OriginVerify__Secret` is set, since only a verified origin guarantees Vercel wrote the value. Leave unset on AWS. |
| `Demo:Enabled` | Turns demo login on or off (`false` in `appsettings.json`; set `Demo__Enabled=true` on Render and Elastic Beanstalk) |
| `Demo:Accounts` | Demo account credentials per role (secrets only) |

### Administrator password (`AdminPassword`)

The institutional administrator account cannot use "Forgot password" (the route answers `403 FORBIDDEN_ROLE`). Its password is set from configuration instead.

| Variable | Example | Purpose |
|---|---|---|
| `AdminPassword__Code` | `emp1` | Code of the real administrator account to update |
| `AdminPassword__NewPassword` | (secret) | New password; it must meet the password policy |

- **When it is read**: when the API starts, after the migrations.
- **What the API does**: it hashes the password as a reset does, then writes a log line, never the password itself.
- **What is refused, with no change**: an account that is not an administrator, a demo account, a weak password, a missing code. A warning appears in the logs.
- **Procedure**: set both variables, restart the service, check the "password of … updated" line in the logs, then **remove `AdminPassword__NewPassword`**. While it stays set, the password is applied again at every start.

The double underscore `__` is ASP.NET Core's section separator: it maps to `AdminPassword:Code` in `appsettings.json`. Never put the password in that file: the repository is public.

### Academic sessions (`Sessions`)

Non-sensitive, set in `appsettings.json`. Changing them moves every session date without touching the code.

| Key | Default | Description |
|---|---|---|
| `Sessions:TimeZone` | `America/Toronto` | Time zone used to decide the current date and phase |
| `Sessions:RegistrationOpensMonthsBefore` | `4` | Registration opens this many months before a session starts |
| `Sessions:ModificationDeadlineDays` | `14` | Days after the start during which courses can be added or dropped freely |
| `Sessions:WithdrawalDeadlineRatio` | `0.6` | Share of the session after which a course can no longer be withdrawn |
| `Sessions:Definitions` | Winter, Summer, Fall | Name, start and end (month and day) of each session |

## Vercel

| Variable | Environments | Description |
|---|---|---|
| `VITE_API_URL` | Production, Preview | `/api` (read at build time) |
| `VITE_GOATCOUNTER_CODE` | Production | GoatCounter site code |
| `ORIGIN_VERIFY_SECRET` | Production, Preview | Random value (`openssl rand -hex 32`). The Vercel middleware (`frontend/app/middleware.js`) sends it to Render in `X-Origin-Verify` on every `/api/*` request; Render's `OriginVerify__Secret` must hold the same value. Read at request time: a change needs a redeploy, not a rebuild of the code. |

## AWS

| Item | Location |
|---|---|
| RDS credentials | Secrets Manager, `rds-credentials` (read by Terraform) |
| Application secrets | Secrets Manager, `myapp/prod/*` (read by the backend through the IAM role) |
| Connection string | Elastic Beanstalk environment variable `DATABASE_URL` |
