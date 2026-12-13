# Adalya Web

Version navigateur du système de caisse Adalya (même logique que l'app Windows native).

## Lancer

```bash
cd web
npm install
npm run dev
```

Au premier lancement, choisissez les PIN admin et caissier (aucun code n'est prédéfini dans l'app).

Les données restent dans le navigateur (`localStorage`). Sauvegarde / restauration JSON depuis Paramètres.

Le code WinForms natif reste à la racine du dépôt ; cette version web est pour itérer rapidement avant de revenir au bureau.
