# Configuration

Sensitive values are never committed. Locally, they go into a `.env` file at the repository root (template: `.env.example`). On AWS, they live in Secrets Manager. In the pipeline, they live in GitHub Secrets.

## Frontend (`frontend/app/.env`)

| Variable | Description |
|---|---|
| `VITE_API_URL` | API base URL, for example `http://localhost:5000/api` |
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
| `Demo:Enabled` | Turns demo login on or off |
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

## AWS

| Item | Location |
|---|---|
| RDS credentials | Secrets Manager, `rds-credentials` (read by Terraform) |
| Application secrets | Secrets Manager, `myapp/prod/*` (read by the backend through the IAM role) |
| Connection string | Elastic Beanstalk environment variable `DATABASE_URL` |
