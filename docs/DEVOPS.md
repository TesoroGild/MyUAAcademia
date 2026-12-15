# DevOps

## Pipeline

```mermaid
flowchart LR
  F["Push feature/** or fix/**"] --> CI["Front CI + back CI<br/>lint, format, build, unit tests"]
  PR["PR to develop / main"] --> E2E["4 parallel test jobs<br/>controllers, real PostgreSQL,<br/>mocked E2E, full-stack E2E"]
  M["Push to main"] --> D["Deployment"]
  D --> AWS["AWS"]
  D --> FREE["Vercel + Render"]
```

| Trigger | Workflow | Steps |
|---|---|---|
| Push to `feature/**`, `fix/**` | `ci-frontend.yml` | Lint (ESLint) → unit and component tests (Vitest) |
| Push to `feature/**`, `fix/**` | `ci-backend.yml` | Format check → build → unit tests (.NET) |
| PR to `develop` / `main` | `integration-e2e.yml` | Four parallel jobs: controller tests (.NET, mocked repositories), database tests (.NET + Testcontainers, real PostgreSQL 18), E2E tests (Playwright, mocked API), full-stack E2E tests (Playwright, real front, API and PostgreSQL) |
| Push to `main` | `deploy-actions.yml` | Deployment to both targets |

The four test jobs run in parallel and do not stop each other. On a push to `main`, the deployment job of `integration-e2e.yml` declares `needs` on all four, so a single red job means nothing is deployed. The full-stack job reads the password of its test admin account from the `E2E_ADMIN_PASSWORD` GitHub secret (see [CONFIGURATION.md](CONFIGURATION.md)).

## Deployment

### Frontend
- **AWS**: Vite build → `aws s3 sync` to `front-static` → CloudFront cache invalidation.
- **Vercel**: `amondnet/vercel-action`.

### Backend
- **AWS**:
  1. Build the Docker image, tagged with the commit SHA.
  2. Push it to ECR.
  3. Generate a `Dockerrun.aws.json` pointing to that image, zip it and upload it to the `eb-deploy` bucket.
  4. Create a new Elastic Beanstalk version and update the environment.
- **Render**: deploy hook, Render builds the image itself.

## Good practices

- Tests split by level: fast ones on every push, heavier ones on PRs, deployment only from `main`.
- Merging blocked when checks fail (branch protection).
- Traceability: every Docker image carries its commit SHA.
- Secrets in GitHub Secrets (pipeline) and AWS Secrets Manager (runtime), never in the repository.
- Reusable deployment workflow (`workflow_call`).
- Same sequence locally as in CI with `runtests.sh` (lint, tests, front and back builds).
- Front-end lint with zero warnings allowed (`--max-warnings 0`).
- Formatting by Prettier, never by hand; ESLint only checks code quality (`eslint-config-prettier` turns off its formatting rules).
- Line endings fixed by `.gitattributes`, whatever each machine's Git settings.
- `npm audit` kept at zero; major upgrades done one at a time, each in its own commit.

## Local checks

Two layers, so that the CI is a safety net and not the first reviewer:

| When | Tool | What it checks |
|---|---|---|
| Every commit | husky + lint-staged | Prettier then ESLint on the staged front-end files only |
| Every commit | husky + commitlint | The message follows Conventional Commits (72 characters max) |
| Before a PR | `npm run check` (repository root) | The full CI sequence: lint, format, unit and E2E tests, builds, `dotnet format`, back-end tests |

The CI runs the same checks again (`prettier --check`, commitlint on the PR's commits), because a hook can be skipped with `--no-verify`.

## Infrastructure as code

- Terraform describes the whole AWS environment (VPC, subnets, security groups, IAM, CloudFront, S3, Elastic Beanstalk, RDS, ECR).
- Remote state on S3 with locking, to prevent two concurrent `apply` runs.
- `terraform destroy` at the end of the free tier, `terraform apply` to recreate.

## Way of working

The project was run for a while by two people, with the method of a company team: issues, small PRs, review by the other developer before merging. That method is paused during a phase of fixes and will resume with the rest of the DevOps roadmap.

Commits follow [Conventional Commits](https://www.conventionalcommits.org/): `type(scope): description`, in the imperative, with scopes such as `web/students` or `api/employees` and a `!` for breaking changes. Each commit covers one topic and builds and passes the tests on its own. When the front end and the back end change together, the contract between them (routes, payloads, error codes) is written down first in a short spec shared by both sides.

## Challenges

Problems met on AWS, Terraform and the pipeline, with their solutions: [DECISIONS.md](DECISIONS.md#cloud-and-cicd).

## Next steps

- Kubernetes.
- Observability: centralised logs and alerts.
- Custom domain and ACM certificate.
