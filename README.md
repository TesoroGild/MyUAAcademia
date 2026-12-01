# MyUA Academia

Plateforme de gestion académique multi-rôles (étudiant, professeur, administration), déployée en continu sur deux cibles : une infrastructure **AWS décrite en Terraform** et une version **gratuite Vercel + Render + Neon**.

<p align="center">
  <a href="https://my-ua-academia.vercel.app" target="_blank">
    <img alt="Aperçu de MyUA Academia" src="./frontend/app/src/assets/img/apercu.png" width="800">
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

## 🚀 Démo

**https://my-ua-academia.vercel.app**

Aucun compte à créer : sur les pages de connexion, un clic suffit pour entrer avec un compte de démonstration (administrateur, directeur, secrétaire, professeur ou étudiant). Ces comptes sont en lecture seule.

> [!NOTE]
> Le backend gratuit (Render) se met en veille après inactivité : le premier chargement peut prendre environ 60 secondes.

## En bref

- **CI/CD multi-cibles** : GitHub Actions teste chaque push, lance les tests E2E sur chaque PR et déploie `main` à la fois sur AWS et sur Vercel/Render.
- **Infrastructure AWS en code** : VPC public/privé, CloudFront, Elastic Beanstalk (Docker), RDS PostgreSQL privé, Secrets Manager, le tout décrit en Terraform.
- **Application full-stack** : React + ASP.NET Core, cinq rôles, workflow de candidature basé sur une machine à états, session par cookie HttpOnly.

## 🏗️ Architecture

### AWS

```mermaid
flowchart LR
  V[Visiteur] --> CF[CloudFront]
  CF -->|"/api/*, /swagger/*"| EB
  CF -->|"le reste (OAC)"| S3F[("S3 front-static")]
  subgraph VPC
    subgraph PUB[Subnet public]
      EB["Elastic Beanstalk<br/>EC2 + Docker .NET"]
    end
    subgraph PRIV[Subnet privé]
      RDS[("RDS PostgreSQL")]
    end
  end
  EB -->|"5432, SG à SG"| RDS
  ECR[ECR] -. image .-> EB
  SM[Secrets Manager] -. rôle IAM .-> EB
```

Une seule distribution CloudFront sert le front (S3 privé) et l'API (Elastic Beanstalk). Front et API partagent donc la même origine, ce qui simplifie le cookie de session. La base n'est pas exposée sur Internet.

Ce déploiement utilise l'offre gratuite AWS d'un an. L'infrastructure est reproductible avec `terraform apply` et sera détruite à la fin de cette période pour éviter les coûts.

### Version gratuite

```mermaid
flowchart LR
  V[Visiteur] --> VE["Vercel (front)"] --> RE["Render (API Docker)"] --> NE[("Neon PostgreSQL")]
```

Détails : [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## 🔄 CI/CD

| Déclencheur | Workflow | Étapes |
|---|---|---|
| Push sur `feature/**`, `fix/**` | `ci-frontend.yml` | Lint (ESLint) → tests unitaires et composants (Vitest) |
| Push sur `feature/**`, `fix/**` | `ci-backend.yml` | Vérification du format → build → tests unitaires (.NET) |
| PR vers `develop` / `main` | `integration-e2e.yml` | Tests de contrôleurs (.NET) → tests E2E (Playwright) |
| Push sur `main` | `deploy-actions.yml` | Déploiement sur AWS et sur Vercel/Render |

| Service | Cible | Méthode |
|---|---|---|
| Frontend | AWS | Build Vite → `s3 sync` → invalidation CloudFront |
| Frontend | Vercel | `amondnet/vercel-action` |
| Backend | AWS | Image Docker → ECR → `Dockerrun.aws.json` sur S3 → nouvelle version Elastic Beanstalk |
| Backend | Render | Deploy hook (build Docker côté Render) |

- Tests par niveau : unitaires à chaque push, E2E sur PR, déploiement uniquement depuis `main`.
- Merge bloqué si les checks échouent.
- Images Docker taguées avec le SHA du commit.
- Secrets dans GitHub Secrets et AWS Secrets Manager, jamais dans le dépôt.
- Workflow de déploiement réutilisable (`workflow_call`).

Détails : [docs/DEVOPS.md](docs/DEVOPS.md)

## ✅ Tests

Couverture ciblée sur les règles métier critiques, sur les trois niveaux de la pyramide.

| Niveau | Front (React) | Back (.NET 9) |
|---|---|---|
| Unitaire | Vitest : règles de mot de passe, calcul de facture | xUnit, Moq, FluentAssertions : bulletin (moyenne, mentions), génération des codes, email et mot de passe initial, dates estimées |
| Composant / API | Vitest + Testing Library : accueil, routes protégées, factures, formulaire d'admission | `WebApplicationFactory` : contrôleurs Contrat et Programme (codes HTTP, règles, validation), repositories mockés |
| E2E | Playwright, côté front : parcours d'admission (avec et sans programme), connexion, démo, déconnexion (API simulée avec page.route()) | — |

> Les tests E2E actuels exécutent le front dans un vrai navigateur avec une API simulée : rapides et stables, ils tournent sur chaque PR. Des E2E sur la pile complète (front, back et PostgreSQL lancés en CI) sont prévus dans la roadmap.

```bash
npm run test:run   # front, Vitest
npm run test:e2e   # front, Playwright
dotnet test        # back
./runtests.sh      # lint, tests et builds, comme en CI
```

## ✨ Fonctionnalités

**Public**
- Accueil avec les filières par niveau.
- Admission en plusieurs étapes, avec 0 à 3 programmes et 120 $ de frais de dossier par programme (paiement simulé).
- Confirmation avec le code permanent, qui sert d'identifiant de connexion.

**Étudiant**
- « Mes candidatures » : suivi de chaque programme (en attente, admis, refusé, inscrit, décliné), réponse aux admissions programme par programme, nouvelle candidature.
- Accès à l'espace étudiant dès qu'un programme est accepté.
- Inscription aux cours (conflits horaires, limite de 5 cours par session), abandon de cours.
- Factures par session et paiement, bulletin, cheminement, emploi du temps.

**Professeur**
- Cours de la session, liste des étudiants par cours, saisie des notes, emploi du temps, disponibilités des salles.

**Administration** (administrateur, directeur, secrétaire)
- Tableau de bord avec les dossiers à traiter.
- Liste des étudiants filtrée par état de dossier, décision par candidature (accepter ou refuser, avec motif).
- Inscription d'étudiants à un programme, création de dossiers.
- Programmes, cours, séances, salles, planning de l'établissement.
- Employés (liste, création, contrats, attribution des professeurs aux cours).

**Transversal**
- Session JWT dans un cookie HttpOnly, revalidée au chargement de l'app.
- Routes protégées par rôle et, pour les étudiants, par phase de candidature.
- Intercepteur axios : session expirée et refus d'accès traités en un seul endroit.
- Connexion démo sans aucun identifiant côté front.

## ⚙️ Démarrage local

### Avec Docker (recommandé)

```bash
git clone https://github.com/TesoroGild/MyUAAcademia
cd MyUAAcademia
cp .env.example .env   # puis remplir les valeurs
docker-compose up --build
```

- Frontend : http://localhost:3000
- API : http://localhost:5000
- Base de données : localhost:5432

```bash
docker-compose down      # arrête les conteneurs
docker-compose down -v   # arrête et supprime les volumes (réinitialise la base)
```

### Sans Docker

Prérequis : [Node.js](https://nodejs.org/) 18+, [.NET 9 SDK](https://dotnet.microsoft.com/download), PostgreSQL ou SQL Server en local.

```bash
# Frontend
cd MyUAAcademia/frontend/app
npm install
npm run dev
```

Backend : ouvrir le dossier backend dans Visual Studio, renseigner la chaîne de connexion, puis lancer le projet.

Variables d'environnement : [docs/CONFIGURATION.md](docs/CONFIGURATION.md)

## ⚠️ Limites connues

- Le paiement est simulé : aucune carte n'est débitée.
- Le compte est créé avant le paiement, des candidatures non payées sont donc possibles.
- Les emails ne sont pas encore envoyés.
- Les comptes de démonstration ne peuvent pas modifier les données.

## 🧭 Roadmap

**DevOps et cloud**
- [ ] Kubernetes
- [ ] Observabilité : logs centralisés et alertes
- [ ] Tests d'intégration sur une vraie base PostgreSQL
- [ ] Domaine personnalisé et certificat HTTPS dédié
- [ ] Reprendre le workflow d'équipe (issues, PR revue par un pair)

**Application**
- [ ] Accès des employés dérivé de leur contrat
- [ ] Emails (boîte de démo intégrée, puis fournisseur réel)
- [ ] Mot de passe oublié par lien avec jeton
- [ ] Suspension de compte avec motif et dates
- [ ] Délai de réponse aux admissions, statut « Retiré »

## 📚 Pour aller plus loin

- [Architecture](docs/ARCHITECTURE.md)
- [DevOps](docs/DEVOPS.md)
- [Défis techniques et décisions](docs/DECISIONS.md)
- [Configuration](docs/CONFIGURATION.md)
