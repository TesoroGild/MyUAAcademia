# Configuration

Les valeurs sensibles ne sont jamais commitées. En local, elles vont dans un fichier `.env` à la racine (modèle : `.env.example`). Sur AWS, elles sont dans Secrets Manager. Dans le pipeline, elles sont dans GitHub Secrets.

## Frontend (`frontend/app/.env`)

| Variable | Description |
|---|---|
| `VITE_API_URL` | URL de base de l'API, par exemple `http://localhost:5000/api` |
| `VITE_PORT` | Port du serveur de développement, par exemple `8080` |

## Backend (`appsettings.json` ou variables d'environnement)

| Variable | Description |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Development` (SQL Server) ou `Production` (PostgreSQL) |
| `DefaultConnection` | Chaîne de connexion en local |
| `DATABASE_URL` | URL de la base au format URI : Neon (version gratuite) ou RDS (injectée dans Elastic Beanstalk) |
| `FRONTEND_URL` | URL du front, pour le CORS |
| `Key` | Clé secrète de signature JWT |
| `Issuer` | Émetteur JWT |
| `ResetKey` | Clé secrète pour la réinitialisation du mot de passe |
| `ResetIssuer` | Émetteur pour la réinitialisation du mot de passe |
| `Demo:Enabled` | Active ou désactive la connexion démo |
| `Demo:Accounts` | Identifiants des comptes démo par rôle (secrets uniquement) |

## AWS

| Élément | Emplacement |
|---|---|
| Identifiants RDS | Secrets Manager, `rds-credentials` (lu par Terraform) |
| Secrets applicatifs | Secrets Manager, `myapp/prod/*` (lus par le backend via le rôle IAM) |
| Chaîne de connexion | Variable d'environnement Elastic Beanstalk `DATABASE_URL` |
