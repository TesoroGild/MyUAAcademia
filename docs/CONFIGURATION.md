# Configuration

Sensitive values are never committed. Locally, they go into a `.env` file at the repository root (template: `.env.example`). On AWS, they live in Secrets Manager. In the pipeline, they live in GitHub Secrets.

## Frontend (`frontend/app/.env`)

| Variable | Description |
|---|---|
| `VITE_API_URL` | API base URL, for example `http://localhost:5000/api` |
| `VITE_PORT` | Development server port, for example `8080` |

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
| `Demo:Enabled` | Turns demo login on or off |
| `Demo:Accounts` | Demo account credentials per role (secrets only) |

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
