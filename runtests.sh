#!/bin/bash
# Même enchaînement que la CI, à lancer avant d'ouvrir une PR : npm run check (depuis la racine)
set -e

step() { printf '\n=== %s ===\n' "$1"; }

cd "$(dirname "$0")"

step "Lint frontend"
cd frontend/app
npm run lint

step "Format frontend (Prettier)"
npm run format:check

step "Tests frontend"
npm run test:run -- --reporter=verbose
CI=true npm run test:e2e

step "Build frontend"
npm run build
cd ../..

step "Build backend"
cd backend
dotnet build

step "Format backend (dotnet format)"
dotnet format --verify-no-changes

step "Tests backend"
dotnet test --logger "console;verbosity=detailed"

step "Tout est vert"
