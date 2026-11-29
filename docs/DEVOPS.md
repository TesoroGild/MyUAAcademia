# DevOps

## Pipeline

```mermaid
flowchart LR
  F["Push feature/** ou fix/**"] --> CI["CI front + CI back<br/>lint, format, build, tests unitaires"]
  PR["PR vers develop / main"] --> E2E["Tests de contrôleurs<br/>+ E2E Playwright"]
  M["Push sur main"] --> D["Déploiement"]
  D --> AWS["AWS"]
  D --> FREE["Vercel + Render"]
```

| Déclencheur | Workflow | Étapes |
|---|---|---|
| Push sur `feature/**`, `fix/**` | `ci-frontend.yml` | Lint (ESLint) → tests unitaires et composants (Vitest) |
| Push sur `feature/**`, `fix/**` | `ci-backend.yml` | Vérification du format → build → tests unitaires (.NET) |
| PR vers `develop` / `main` | `integration-e2e.yml` | Tests de contrôleurs (.NET, repositories mockés) → tests E2E (Playwright, API mockée) |
| Push sur `main` | `deploy-actions.yml` | Déploiement sur les deux cibles |

## Déploiement

### Frontend
- **AWS** : build Vite → `aws s3 sync` vers `front-static` → invalidation du cache CloudFront.
- **Vercel** : `amondnet/vercel-action`.

### Backend
- **AWS** :
  1. Build de l'image Docker, taguée avec le SHA du commit.
  2. Push vers ECR.
  3. Génération du `Dockerrun.aws.json` pointant vers cette image, zippé et envoyé sur le bucket `eb-deploy`.
  4. Création d'une nouvelle version Elastic Beanstalk et mise à jour de l'environnement.
- **Render** : deploy hook, Render construit l'image lui-même.

## Bonnes pratiques

- Tests séparés par niveau : rapides à chaque push, plus lourds sur PR, déploiement uniquement depuis `main`.
- Merge bloqué si les checks échouent (branch protection).
- Traçabilité : chaque image Docker porte le SHA de son commit.
- Secrets dans GitHub Secrets (pipeline) et AWS Secrets Manager (runtime), jamais dans le dépôt.
- Workflow de déploiement réutilisable (`workflow_call`).
- Même enchaînement en local qu'en CI avec `runtests.sh` (lint, tests, builds front et back).

## Infrastructure en code

- Terraform décrit tout l'environnement AWS (VPC, subnets, security groups, IAM, CloudFront, S3, Elastic Beanstalk, RDS, ECR).
- State distant sur S3 avec verrouillage, pour éviter deux `apply` simultanés.
- `terraform destroy` en fin d'offre gratuite, `terraform apply` pour recréer.

## Méthode de travail

Le projet a été mené un temps à deux, avec la méthode d'une équipe en entreprise : issues, petites PR, revue par l'autre développeur avant merge. Cette méthode est en pause pendant une phase de corrections, et reprendra avec la suite de la roadmap DevOps.

## Difficultés rencontrées

Les problèmes rencontrés sur AWS, Terraform et le pipeline, avec leurs solutions : [DECISIONS.md](DECISIONS.md#cloud-et-cicd).

## Prochaines étapes

- Kubernetes.
- Observabilité : logs centralisés et alertes.
- Tests d'intégration sur une vraie base PostgreSQL dans le pipeline.
- Domaine personnalisé et certificat ACM.
