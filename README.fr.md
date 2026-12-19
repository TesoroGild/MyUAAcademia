# MyUA Academia

> *The English version of this document is available here: [README.md](README.md).*

Projet de **CI/CD multi-cibles et d'infrastructure en code**, construit autour d'une plateforme de gestion académique multi-rôles (étudiant, professeur, administration). Il est déployé en continu sur deux cibles : une infrastructure **AWS décrite en Terraform** et une version **gratuite Vercel + Render + Neon**.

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

Aucun compte à créer : sur les pages de connexion, un clic suffit pour entrer avec un compte de démonstration (administrateur, directeur, secrétaire, professeur ou étudiant). Ces comptes ne peuvent modifier ni le catalogue ni les comptes, et ne travaillent que sur des étudiants démo ([détails](#-modèle-de-sécurité)).

> [!NOTE]
> Le backend gratuit (Render) se met en veille après inactivité : le premier chargement peut prendre environ 60 secondes.

> [!NOTE]
> La documentation technique ([docs/](docs/)) est en anglais.

## En bref

- **CI/CD multi-cibles** : GitHub Actions lance les tests unitaires à chaque push et quatre jobs de test en parallèle sur chaque PR : tests back avec dépôts simulés, tests back sur un vrai PostgreSQL (Testcontainers), tests E2E avec API simulée, et tests E2E full-stack sur le vrai front, la vraie API et la vraie base. `main` n'est déployé sur AWS et sur Vercel/Render que si les quatre sont verts.
- **Infrastructure AWS en code** : VPC public/privé, CloudFront, Elastic Beanstalk (Docker), RDS PostgreSQL privé, Secrets Manager, le tout décrit en Terraform.
- **Application full-stack** : React + ASP.NET Core, cinq rôles, workflow de candidature basé sur une machine à états, sessions à la québécoise, accès des employés dérivé de leur contrat, session par cookie HttpOnly.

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

Détails (en anglais) : [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## 🔄 CI/CD

| Déclencheur | Workflow | Étapes |
|---|---|---|
| Push sur `feature/**`, `fix/**` | `ci-frontend.yml` | Lint (ESLint) → tests unitaires et composants (Vitest) |
| Push sur `feature/**`, `fix/**` | `ci-backend.yml` | Vérification du format → build → tests unitaires (.NET) |
| PR vers `develop` / `main` | `integration-e2e.yml` | Quatre jobs en parallèle : tests de contrôleurs (.NET, dépôts simulés), tests de base de données (.NET, vrai PostgreSQL), tests E2E avec API simulée (Playwright), tests E2E full-stack (Playwright) |
| Push sur `main` | `deploy-actions.yml` | Déploiement sur AWS et sur Vercel/Render |

| Service | Cible | Méthode |
|---|---|---|
| Frontend | AWS | Build Vite → `s3 sync` → invalidation CloudFront |
| Frontend | Vercel | `amondnet/vercel-action` |
| Backend | AWS | Image Docker → ECR → `Dockerrun.aws.json` sur S3 → nouvelle version Elastic Beanstalk |
| Backend | Render | Deploy hook (build Docker côté Render) |

- Tests par niveau : unitaires à chaque push, base de données et E2E sur PR, déploiement uniquement depuis `main`.
- Sur `main`, le déploiement ne démarre que si les quatre jobs de test de `integration-e2e.yml` sont verts.
- Merge bloqué si les checks échouent.
- Images Docker taguées avec le SHA du commit.
- Secrets dans GitHub Secrets et AWS Secrets Manager, jamais dans le dépôt.
- Workflow de déploiement réutilisable (`workflow_call`).
- Conventional Commits (`type(scope): description`), un sujet par commit.

Détails (en anglais) : [docs/DEVOPS.md](docs/DEVOPS.md)

## ✅ Tests

Couverture ciblée sur les règles métier critiques, sur les trois niveaux de la pyramide.

| Niveau | Front (React) | Back (.NET 9) |
|---|---|---|
| Unitaire | Vitest : sessions et phases d'inscription, planning et chevauchement des créneaux, hook de recherche, tri et pagination, téléphone, date de naissance, mot de passe, frais, gestion des erreurs des services, synchronisation de session entre onglets | xUnit, Moq, FluentAssertions : calendrier des sessions, machine à états et règles des candidatures, règles d'emploi (contrats, délai de grâce), politique de mot de passe, bulletin, codes et courriels, JWT |
| Composant / API | Vitest + Testing Library : admission, connexion, candidatures, inscription aux cours, profils, listes d'étudiants et d'employés, attribution des contrats, planning, routes protégées | `WebApplicationFactory` : contrôleurs (auth, utilisateurs, employés, contrats, programmes, cours, candidatures), policies `ActiveStudent` et `NotDemo`, portée des comptes démo, vérification du propriétaire des données, accès sécurisé aux fichiers |
| Base de données (vrai PostgreSQL) | — | xUnit + Testcontainers sur un PostgreSQL 18 créé vide : migrations EF et seed, valeurs d'enum stockées lisibles, contraintes d'unicité, repositories, tests de fumée de l'API avec une vraie connexion démo. Aucun mock |
| E2E, API simulée | Playwright, côté front : parcours d'admission (avec et sans programme), connexion, démo, déconnexion (API simulée avec `page.route()`) | — |
| E2E, pile complète | Playwright sur le vrai front, la vraie API et un vrai PostgreSQL créé vide en CI : connexion démo par rôle, admission, candidature → décision du personnel → réponse de l'étudiant, inscription à un cours et facture générée, paiement d'une facture, refus `403 DEMO_ACCOUNT`. Aucun `page.route()`, vrai cookie `SESSION_ID` | — |

> Les E2E à API simulée sont rapides et ne vérifient que les écrans. Les tests de base de données et de pile complète vérifient ce que les mocks ne peuvent pas voir : les migrations s'appliquent sur une base vide, les valeurs stockées se relisent, et le front, l'API et la base fonctionnent ensemble. Ils tournent sur chaque PR, en parallèle, et un échec bloque le déploiement. Détails de la suite full-stack : [frontend/app/e2e-fullstack/README.md](frontend/app/e2e-fullstack/README.md).

```bash
npm run test:run   # front, Vitest
npm run test:e2e             # front, Playwright (API simulée)
npm run test:e2e:fullstack   # front, Playwright sur la vraie API et PostgreSQL (mise en place : e2e-fullstack/README.md)
dotnet test                  # back (les tests sur vrai PostgreSQL de tests/Databases demandent Docker)
./runtests.sh                # lint, tests et builds ; la suite E2E full-stack ne tourne qu'en CI
```

## ✨ Fonctionnalités

**Public**
- Accueil avec les filières par niveau, le fonctionnement de l'admission et l'accès à la démo.
- Admission en plusieurs étapes, avec 0 à 3 programmes et 120 $ de frais de dossier par programme (paiement simulé).
- Confirmation avec le code permanent, qui sert d'identifiant de connexion.

**Étudiant**
- « Mes candidatures » : suivi de chaque programme (en attente, admis, refusé, inscrit, décliné), réponse aux admissions programme par programme, nouvelle candidature.
- Accès à l'espace étudiant dès qu'un programme est accepté.
- Inscription aux cours par session et année, avec un message clair pour chaque refus (conflit d'horaire, 5 cours par session, inscriptions fermées…), abandon de cours.
- Factures par session et paiement, bulletin, cheminement, emploi du temps.
- Profil : coordonnées et mot de passe (l'état civil est corrigé par le personnel).

**Professeur**
- Cours de la session, liste des étudiants par cours, saisie des notes, emploi du temps de la session en cours, disponibilités des salles.

**Administration** (administrateur, directeur, secrétaire)
- Tableau de bord avec les dossiers à traiter.
- Liste des étudiants filtrée par état de dossier, faculté et département ; décision par candidature (accepter ou refuser, avec motif).
- Dossier étudiant : programmes en cours, documents joints (aperçu sécurisé), correction de l'état civil.
- Programmes par niveau, cours, séances, salles ; planning de l'établissement et des salles, une session à la fois.
- Inscription hors délai par le personnel, copie des séances d'une session à l'autre.
- Employés : liste avec statut (en poste, fin de contrat, hors poste, suspendu), suspension, postes dont le contrat accorde le rôle, attribution des contrats, attribution des professeurs aux cours.
- Recherche, tri naturel et pagination sur les listes longues.

**Transversal**
- Session JWT dans un cookie HttpOnly, revalidée au chargement de l'app et synchronisée entre les onglets.
- Routes protégées par rôle et, pour les étudiants, par phase de candidature.
- Intercepteur axios unique : session expirée, refus d'accès et fin de session (suspension, fin de contrat) traités en un seul endroit. Un 403 ne déconnecte jamais.
- Connexion démo sans aucun identifiant côté front.
- Limitation du nombre de requêtes par IP sur la connexion, la démo et l'inscription.
- Saisie internationale du téléphone, stocké au format E.164.
- Statistiques de visite sans cookie (GoatCounter), sans identifiant dans les chemins de page.

## 🔒 Modèle de sécurité

Chaque règle ci-dessous est appliquée par l'API à chaque requête ; le front ne fait que la refléter.

**Session**
- JWT signé par l'API, conservé dans un cookie `HttpOnly` et `Secure` (`SESSION_ID`, 2 heures) : le JavaScript du front ne le lit jamais.
- CORS limité à l'origine du front.
- Mots de passe hachés avec le `PasswordHasher` d'ASP.NET Core Identity (PBKDF2, sel aléatoire par mot de passe), 10 caractères minimum.
- Limitation par IP : connexion et réinitialisation 10 requêtes/min, connexion démo 30/min, inscription 5 par 10 min.

**Autorisations**

| Contrôle | Refus |
|---|---|
| Rôle de la route | `403 FORBIDDEN_ROLE` |
| Un étudiant ne lit ou ne modifie que ses propres données | `403 NOT_OWNER` |
| Les routes du portail étudiant exigent une candidature acceptée | `403 PHASE_NOT_ACTIVE` |
| L'accès d'un employé vient de son contrat en cours, vérifié à la connexion et au chargement de l'application | `403 ACCOUNT_SUSPENDED`, `403 NO_ACTIVE_CONTRACT` |

Tous les refus ont la même forme, `{ success: false, code, message }`, et le front les traite dans un seul intercepteur.

**Comptes de démonstration**

Les comptes démo sont partagés entre tous les visiteurs : aucun visiteur ne doit pouvoir casser la démo du suivant.

| Domaine | Compte démo |
|---|---|
| Catalogue : salles, séances, cours, programmes, postes | Lecture seule |
| Comptes et accès : créer un employé, attribuer ou terminer un contrat, suspendre, supprimer un étudiant, changer un mot de passe | Refusé |
| Parcours académique : candidatures, inscription aux cours, factures et paiements, notes, profil étudiant | Permis sur les étudiants démo seulement |

Les refus répondent `403 DEMO_ACCOUNT`. Les deux listes sont testées route par route (`DemoReadOnlyRoutesTests`, `DemoScopedRoutesTests`).

**Mots de passe**
- « Mot de passe oublié » demande le code et le courriel personnel, puis délivre un jeton signé de 10 minutes dans un cookie `HttpOnly`. Il est refusé aux comptes démo et au compte administrateur.
- Le mot de passe administrateur se définit par la configuration au démarrage de l'API ([docs/CONFIGURATION.md](docs/CONFIGURATION.md), en anglais).

**Fichiers et secrets**
- Les documents d'admission ne sont servis qu'à leur propriétaire ou au personnel, avec un nom de fichier assaini et une liste blanche de types.
- Aucun secret dans le dépôt : `.env` local, GitHub Secrets, AWS Secrets Manager. Les fichiers téléversés et les fichiers de variables Terraform sont ignorés par Git.

**Réseau et navigateur**
- HTTPS uniquement : le HTTP est redirigé, et `Strict-Transport-Security` (un an) indique au navigateur de ne plus jamais tenter le HTTP.
- Une Content-Security-Policy liste les seules sources que les pages peuvent charger : nos propres scripts, le script de statistiques et l'API. Un script injecté ne pourrait ni s'exécuter ni envoyer de données ailleurs. Les pages ne peuvent pas être affichées dans un cadre (`frame-ancestors 'none'`).
- Le script de statistiques est figé sur une version précise, avec Subresource Integrity : le navigateur le refuse si un seul octet change.
- Sur AWS, l'instance de l'API n'accepte que le trafic de CloudFront (liste de préfixes gérée par AWS, groupe de sécurité par défaut d'Elastic Beanstalk désactivé) : impossible de la joindre en direct, en HTTP clair ou en contournant les en-têtes de sécurité.
- Derrière un proxy, l'IP utilisée pour la limitation est lue depuis la droite de `X-Forwarded-For`, avec exactement autant d'entrées que de proxys (1 sur Render, 2 sur AWS) : un client ne peut pas la choisir.

**Limites connues**
- Une suspension ou une fin de contrat s'applique à la prochaine connexion ou au prochain chargement de l'application : une session déjà ouverte garde son jeton jusqu'à expiration (2 heures au plus).
- « Mot de passe oublié » n'envoie pas encore de courriel : le code et le courriel personnel sont la seule preuve.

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

Variables d'environnement (en anglais) : [docs/CONFIGURATION.md](docs/CONFIGURATION.md)

## ⚠️ Limites connues

- Le paiement est simulé : aucune carte n'est débitée.
- Le compte est créé avant le paiement, des candidatures non payées sont donc possibles.
- Les emails ne sont pas encore envoyés.
- Les doubles réservations de salle sont contrôlées par le front seulement, pas encore par l'API.
- Le rôle secrétaire a pour l'instant les droits du directeur ; ses règles propres restent à définir.

## 🧭 Roadmap

**DevOps et cloud**
- [ ] Kubernetes (cluster local, EKS en option)
- [ ] Observabilité : logs centralisés et alertes (CloudWatch), métriques et tableaux de bord (Prometheus, Grafana)
- [x] Tests d'intégration sur une vraie base PostgreSQL (tests back et E2E full-stack, en CI)
- [ ] Domaine personnalisé et certificat HTTPS (Route 53, ACM)

**Application**
- [ ] Emails (boîte de démo intégrée, puis fournisseur réel), avec le mot de passe oublié par lien
- [ ] Rôle secrétaire
- [ ] Espace professeur : listes de classe de ses propres cours, réservation de salle (interface de démonstration)
- [ ] Paiement en ligne (mode test)

## 📚 Pour aller plus loin (en anglais)

- [Architecture](docs/ARCHITECTURE.md)
- [DevOps](docs/DEVOPS.md)
- [Défis techniques et décisions](docs/DECISIONS.md)
- [Configuration](docs/CONFIGURATION.md)
