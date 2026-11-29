# Architecture

## Vue d'ensemble

L'application est une SPA React servie statiquement et une API ASP.NET Core (.NET 9) conteneurisée, adossée à PostgreSQL. Elle est déployée sur deux cibles à partir du même pipeline :

| Cible | Front | API | Base | Rôle |
|---|---|---|---|---|
| AWS | S3 + CloudFront | Elastic Beanstalk (Docker) | RDS PostgreSQL | Version cloud, infrastructure en Terraform |
| Gratuite | Vercel | Render (Docker) | Neon | Démo permanente |

## AWS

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
  S3D[("S3 eb-deploy")] -. "Dockerrun.aws.json" .-> EB
  SM[Secrets Manager] -. rôle IAM .-> EB
```

### Composants

**CloudFront**
- Une seule distribution, deux origines : S3 pour le front, Elastic Beanstalk pour `/api/*` et `/swagger/*`.
- Une CloudFront Function renvoie `index.html` pour les routes de la SPA (rechargement d'une page comme `/applications`).
- Certificat `*.cloudfront.net` par défaut.

**S3**
- `front-static` : le build React. Bucket privé, lisible uniquement par CloudFront via Origin Access Control.
- `eb-deploy` : les paquets de déploiement d'Elastic Beanstalk.

**Elastic Beanstalk**
- Plateforme Docker, mode `SingleInstance` : Elastic Beanstalk gère une instance EC2 qui exécute le conteneur .NET.
- L'image vient d'ECR. Le paquet de déploiement (`.zip` contenant `Dockerrun.aws.json`) passe par le bucket `eb-deploy`.
- Pas de load balancer : une seule instance suffit pour ce projet.

**RDS PostgreSQL**
- `db.t3.micro`, `publicly_accessible = false`, dans un subnet privé.
- Son security group n'accepte le port 5432 que depuis le security group d'Elastic Beanstalk.

**Réseau**
- Un VPC avec un subnet public (Elastic Beanstalk) et un subnet privé (RDS), un Internet Gateway et une table de routage.

**IAM**
- Rôle de l'instance EC2 : WebTier, lecture seule sur ECR, accès Secrets Manager restreint à `myapp/prod/*`, SSM.
- Rôle de service Elastic Beanstalk.

**Secrets**
- `rds-credentials` dans Secrets Manager, lu par Terraform à la création de la base.
- Secrets applicatifs lus par le backend au démarrage, via le rôle IAM de l'instance.
- Chaîne de connexion injectée dans Elastic Beanstalk par la variable `DATABASE_URL` (format URI), le nom exact que lit le backend.

**Terraform**
- State stocké sur S3 avec verrouillage.
- Toute l'infrastructure ci-dessus est recréable avec `terraform apply` et supprimable avec `terraform destroy`.

### Coûts

Ce déploiement tient dans l'offre gratuite AWS d'un an. À la fin de cette période, l'infrastructure sera détruite et la démo restera sur la version gratuite. C'est l'intérêt d'avoir l'infrastructure en code : elle peut être recréée à l'identique.

## Version gratuite

```mermaid
flowchart LR
  V[Visiteur] --> VE["Vercel (front)"] --> RE["Render (API Docker)"] --> NE[("Neon PostgreSQL")]
```

Le backend Render se met en veille après inactivité, d'où un démarrage à froid d'environ 60 secondes au premier accès.

## Session et cookies : ce que change l'architecture

La session est un JWT stocké dans un cookie HttpOnly, invisible pour le JavaScript du front.

- **Sur AWS**, front et API passent par la même distribution CloudFront : même origine, le cookie est envoyé naturellement.
- **Sur Vercel + Render**, front et API sont sur deux domaines différents : le cookie doit être envoyé en cross-site, ce qui impose `SameSite=None; Secure`, donc HTTPS de bout en bout.

## Application

**Front**
- React 18, Vite, Tailwind, Flowbite, react-router v6.
- Un intercepteur axios unique : un 401 vide la session locale et renvoie à la connexion, un 403 est traité selon son `code` (`PHASE_NOT_ACTIVE`, `DEMO_ACCOUNT`...).
- Routes protégées par rôle, et par phase pour les étudiants.

**Back**
- ASP.NET Core (.NET 9), Entity Framework Core, AutoMapper.
- EF Core configuré selon l'environnement : SQL Server en local, PostgreSQL en production.

**Candidatures : une machine à états**

Chaque candidature (un étudiant, un programme) a son propre statut :

```mermaid
stateDiagram-v2
  [*] --> Pending : candidature
  Pending --> Accepted : administration
  Pending --> Refused : administration
  Accepted --> Enrolled : étudiant
  Accepted --> Declined : étudiant
  Refused --> [*]
  Enrolled --> [*]
  Declined --> [*]
```

La « phase » de l'étudiant (`none`, `waiting`, `choosing`, `refused`, `active`) est calculée par le back à partir de ces statuts, et décide de ce que le front lui montre.
