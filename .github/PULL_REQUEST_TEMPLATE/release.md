## 📋 Description

Release `develop` → `main` du __ (date).
Résumé en une phrase : __

## 🎯 Type of change

- [x] ⚙️ Chore (release)

## 📝 Details of changes

PR incluses dans cette release (une ligne par PR, le détail est dans chaque PR) :

- #__ : __
- #__ : __
- #__ : __

## ⚠️ Changements cassants

- [ ] Aucun
- [ ] Oui : __

## 🚀 Déploiement

À faire **avant** le merge :
- [ ] Secrets GitHub à créer : __
- [ ] Variables d'environnement (Render / Vercel / AWS) : __
- [ ] Migrations EF Core (appliquées au démarrage via `Migrate()`) : __ (aucune / nom de la migration)
- [ ] Données à préparer en base : __

À vérifier **après** le déploiement :
- [ ] Front en ligne (Vercel + CloudFront) et API qui répond
- [ ] Connexion + une action clé testées en prod : __

## 🧪 Tests

- [ ] CI verte sur `develop` (backend, frontend, intégration/E2E)
- [ ] `bash runtests.sh` : __
- Total : __ tests front, __ unit back, __ intégration back

## 🔗 Tickets

À fermer à la release (les `Fixes` des PR de feature ne ferment rien tant que `main` n'est pas touchée) :

- Fixes #__
- Fixes #__

## 🔙 Rollback

En cas de problème : __ (ex. revert de la PR de release, redéployer le tag précédent, la migration est-elle réversible ?)