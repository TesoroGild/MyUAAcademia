# Défis techniques et décisions

Chaque entrée suit le même format : le contexte, le problème, la solution retenue et ce que j'en retiens.

## Hébergement

### Évolution de l'hébergement
- **Contexte** : un projet portfolio doit rester en ligne sans coût.
- **Parcours** :
  1. Railway (front, back, base) pendant un mois d'essai gratuit.
  2. Vercel + Render + Neon, entièrement gratuits, toujours en place comme démo permanente.
  3. AWS, pour pratiquer une architecture cloud réelle pendant l'offre gratuite d'un an.
- **Ce que j'en retiens** : garder l'application conteneurisée et la configuration dans des variables d'environnement rend chaque migration d'hébergeur peu coûteuse.

### Une seule distribution CloudFront pour le front et l'API
- **Contexte** : sur AWS, le front est sur S3 et l'API sur Elastic Beanstalk.
- **Problème** : deux domaines séparés imposeraient des cookies cross-site et une configuration CORS plus large.
- **Solution** : une distribution CloudFront avec deux origines, `/api/*` vers Elastic Beanstalk et le reste vers S3.
- **Ce que j'en retiens** : front et API sur la même origine, le cookie de session circule sans contournement.

## Cloud et CI/CD

### Front et API sur deux distributions CloudFront qui ne se parlaient pas
- **Problème** : deux distributions, donc deux domaines, ce qui créait des soucis de CORS. Avant cela, le front en HTTPS appelait l'API Elastic Beanstalk en HTTP, et le navigateur bloquait les appels (mixed content).
- **Solution** : une seule distribution avec deux origines et un routage par chemin, `/api/*` et `/swagger/*` vers Elastic Beanstalk, le reste vers S3. CloudFront termine le HTTPS côté visiteur.
- **Ce que j'en retiens** : une origine unique règle d'un coup HTTPS, CORS et cookies.

### Le fallback SPA masquait Swagger
- **Problème** : pour qu'une route React rechargée ne renvoie pas une erreur 403 ou 404, ces erreurs étaient redirigées vers `index.html`. La règle s'appliquait à toute la distribution, et `/swagger` affichait la page React.
- **Solution** : un comportement de cache dédié à `/api/*` et `/swagger/*`, et une CloudFront Function de fallback attachée seulement au comportement par défaut.
- **Ce que j'en retiens** : une règle globale de distribution touche aussi l'API, il faut cibler le comportement concerné.

### 502 Bad Gateway au démarrage d'Elastic Beanstalk
- **Problème** : l'environnement passait en « Degraded » et l'API répondait 502.
- **Cause** : l'image .NET 8+ écoute sur le port 8080 sans que le proxy le sache, et des variables manquantes faisaient planter le conteneur (`Section 'Key' not found`).
- **Solution** : `ASPNETCORE_URLS=http://+:8080`, un port aligné dans `Dockerrun.aws.json`, les variables manquantes ajoutées, et la lecture des logs Elastic Beanstalk pour trouver l'exception réelle.
- **Ce que j'en retiens** : un 502 dit seulement que le proxy ne joint pas l'application. La cause est dans les logs du conteneur.

### L'instance ne pouvait pas récupérer l'image Docker
- **Problème** : `not authorized to perform ecr:GetAuthorizationToken`.
- **Solution** : attacher `AmazonEC2ContainerRegistryReadOnly` au rôle EC2 d'Elastic Beanstalk.
- **Ce que j'en retiens** : c'est l'instance qui tire l'image, c'est donc son rôle qui doit avoir le droit, pas celui du pipeline.

### Secrets Manager introuvable ou refusé
- **Cause** : l'ARN d'un secret se termine par un suffixe aléatoire de 6 caractères, et la région du code ne correspondait pas à celle du secret.
- **Solution** : une policy limitée à `secretsmanager:GetSecretValue`, avec un wildcard sur le suffixe (`...:secret:myua-secrets-*`), et une région alignée.
- **Ce que j'en retiens** : on peut rester sur le moindre privilège tout en tolérant le suffixe généré par AWS.

### Accéder à une base RDS privée depuis mon poste
- **Problème** : RDS n'est pas accessible publiquement, DBeaver ne pouvait donc pas s'y connecter.
- **Solution** : un tunnel SSM (`AWS-StartPortForwardingSessionToRemoteHost`), puis DBeaver connecté sur `localhost`. L'instance doit avoir le rôle `AmazonSSMManagedInstanceCore`.
- **Ce que j'en retiens** : on garde la base privée et on passe par un tunnel, au lieu d'ouvrir le port 5432.

### Nom de variable différent entre Terraform et le code
- **Problème** : le backend ne trouvait pas sa chaîne de connexion sur AWS.
- **Cause** : Terraform définissait `DB_CONNECTION_STRING`, alors que le code lit `DATABASE_URL` (format URI).
- **Solution** : Terraform injecte désormais `DATABASE_URL`, le nom exact lu par le code.
- **Ce que j'en retiens** : le nom des variables d'environnement fait partie du contrat entre l'infrastructure et l'application.

### Terraform : `count` dépendant d'une valeur inconnue avant l'apply
- **Problème** : la policy du bucket S3 utilisait un `count` qui dépendait de l'ARN CloudFront, qui n'existe qu'après la création de la distribution.
- **Solution** : sortir `aws_s3_bucket_policy` du module et la déclarer à la racine, sans `count`.
- **Ce que j'en retiens** : `count` doit être connu au moment du plan, il ne peut pas dépendre d'une ressource à créer.

### Terraform : destruction bloquée par des dépendances
- **Problème** : `failed to delete: [AWSEBSecurityGroup]`.
- **Cause** : la règle d'un autre security group, ou une interface réseau pas encore libérée, référençait encore ce groupe.
- **Solution** : retirer les références, attendre la libération des interfaces, puis relancer la suppression.
- **Ce que j'en retiens** : détruire demande de comprendre le graphe de dépendances autant que créer.

### Relancer le pipeline sur le même commit échouait
- **Problème** : `Application Version ... already exists`.
- **Cause** : le libellé de version Elastic Beanstalk reprenait le SHA du commit, qui ne change pas quand on relance.
- **Solution** : un libellé unique, `${{ github.sha }}-$(date +%s)`. L'image Docker garde le SHA seul, pour la traçabilité.

## Backend

### Migration .NET 8 vers .NET 9
- **Problème** : incompatibilité d'AutoMapper avec .NET 8.
- **Solution** : mise à jour via `dotnet outdated --upgrade`, puis clean, rebuild et vidage du cache NuGet, sur une branche dédiée avant le merge.
- **Ce que j'en retiens** : isoler une montée de version sur sa propre branche permet de revenir en arrière sans risque.

### Authentification JWT dans un cookie HttpOnly
- **Problème** : le cookie de session HttpOnly n'était pas transmis au front.
- **Solution** : les attributs `HttpOnly` et `Secure` exigent HTTPS. Le backend est passé de HTTP à HTTPS en développement, avec un certificat Kestrel.
- **Ce que j'en retiens** : un cookie sécurisé impose HTTPS dès le développement, pas seulement en production.

### Passage de SQL Server à PostgreSQL
- **Problème** : Railway ne propose pas SQL Server.
- **Solution** : choix du fournisseur EF Core selon `ASPNETCORE_ENVIRONMENT`, avec des migrations séparées pour chaque fournisseur (générées avec `ASPNETCORE_ENVIRONMENT=Production` pour PostgreSQL).
- **Ce que j'en retiens** : rendre le fournisseur de base configurable dès le début évite de réécrire le modèle.

### Collations SQL Server incompatibles avec PostgreSQL
- **Problème** : `UseCollation("SQL_Latin1_General_CP1_CS_AS")` faisait échouer le démarrage sur PostgreSQL.
- **Solution** : suppression des collations explicites, PostgreSQL appliquant une collation UTF-8 compatible par défaut.

### Index filtré multi-fournisseurs
- **Problème** : `HasFilter("[IsContractOver] = 0")` utilise la syntaxe SQL Server (crochets, entier), refusée par PostgreSQL.
- **Solution** : filtre choisi selon l'environnement, `"\"is_contract_over\" = false"` pour PostgreSQL.

### Conventions de nommage et migration des données
- **Problème** : avoir les mêmes données en développement et en production, alors que les tables étaient en PascalCase d'un côté et en snake_case de l'autre (avec des tables en double).
- **Solution** : `UseSnakeCaseNamingConvention` côté EF Core, mapping explicite des tables, migration des données avec DBeaver.

## Application

### Un statut par candidature plutôt que deux booléens
- **Contexte** : un étudiant pouvait postuler à plusieurs programmes.
- **Problème** : deux booléens (`isEnrolled`, `isValidated`) sur l'étudiant ne pouvaient pas représenter « admis à un programme, refusé à un autre ».
- **Solution** : un statut par candidature (`Pending`, `Accepted`, `Refused`, `Enrolled`, `Declined`), avec des transitions explicites et une phase étudiant calculée par le back.
- **Ce que j'en retiens** : modéliser les états avant de coder les écrans évite d'avoir deux sources de vérité.

### Connexion démo sans secret côté front
- **Problème** : afficher les identifiants des comptes démo dans le front les rend publics dans le bundle et l'historique git.
- **Solution** : le front envoie seulement un rôle à `POST /api/Auth/demo-login`. Le back lit les identifiants dans sa configuration, n'accepte que des comptes d'une liste blanche, peut être désactivé par configuration et applique un rate limit.
- **Ce que j'en retiens** : même pour un compte sans valeur, ne pas exposer de secret ne coûte presque rien.
