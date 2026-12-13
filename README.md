# Adalya

Système de caisse restaurant-café.

## Version native Windows

À la racine : application WinForms (`.exe`) — voir `LISEZMOI-NATIF.txt`.

Sur le PC caisse : copiez `Adalya.exe` + `Adalya.exe.config`, ou recompilez avec `Construire-Natif.bat` après mise à jour du code (lieux sans tables, prix par lieu, cartes employés, thème ardoise/cyan).

## Version web

Dossier [`web/`](web/) — même fonctionnalités principales dans le navigateur (pour itérer rapidement).

```bash
cd web && npm install && npm run dev
```

Au premier lancement web, choisissez les PIN admin et caissier.
