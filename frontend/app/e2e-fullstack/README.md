# Suite Playwright « full-stack »

Tests de bout en bout sur la **vraie pile** : le front, l'API .NET et un PostgreSQL 18 créé vide, rempli uniquement par les
migrations EF et le seed de l'application (`Database__MigrateOnStartup=true`). Rien n'est simulé.

| Suite | Dossier | Réseau | Base |
|---|---|---|---|
| Mockée (rapide) | `e2e/` | tout `/api` est intercepté | aucune |
| **Full-stack** | `e2e-fullstack/` | vraies requêtes HTTP, vrai cookie `SESSION_ID` | PostgreSQL réel |

## Règles

- Aucune interception du réseau dans ce dossier. `npm run check:fullstack-mocks` échoue si une interception apparaît ;
  la CI le lance avant les tests.
- Les tests ne dépendent pas de l'ordre d'exécution : ils créent leurs propres données (codes uniques) ou n'utilisent que
  les comptes démo du seed. Aucune date en dur : les phases de session dépendent du jour courant.
- Pas de réessai (`retries: 0`) : un test instable doit se voir.

## Lancer en local

1. Un PostgreSQL 18 vide, par exemple :
   `docker run --rm -d --name myua-e2e-db -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=myuaacademia_test -p 5432:5432 postgres:18`
2. L'API, depuis `backend/` (variables identiques à celles du job `e2e-fullstack` de `integration-e2e.yml`) :
   `ASPNETCORE_ENVIRONMENT=Testing Database__MigrateOnStartup=true Demo__Enabled=true DATABASE_URL="postgres://postgres:postgres@localhost:5432/myuaacademia_test?sslmode=disable" dotnet run --project src --no-launch-profile`
   (plus `Key`, `Issuer`, `FRONTEND_URL=http://localhost:5173`).
3. Depuis `frontend/app/` : `VITE_API_URL=http://localhost:8080/api npm run test:e2e:fullstack`

Pour repartir d'une base vide, arrêter le conteneur (`docker rm -f myua-e2e-db`) et le recréer.
