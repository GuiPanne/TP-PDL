# TP-PDL — LaTournante

Repo du sujet 7 : Plateforme d'organisation de tournois

## Stack technique

- **Frontend** : React + TypeScript, bundlé avec Vite (`Frontend/`). Projet vide pour le moment (page d'accueil de base).
- **Backend** : API .NET 10 en C#, architecture en couches **Controller → Service → Data** (`Backend/LaTournante.Api/`).
  - Accès aux données via **Entity Framework Core** (provider `Npgsql.EntityFrameworkCore.PostgreSQL`).
  - Documentation d'API via Swagger/OpenAPI (Swashbuckle), disponible en environnement `Development`.
- **Base de données** : PostgreSQL 16 (image officielle `postgres:16` depuis Docker Hub).
- **Orchestration** : Docker Compose (`Docker/docker-compose.yml`) qui lance les 3 services ensemble (`db`, `backend`, `frontend`), configurés via un fichier `.env`.

## Démarrer le projet avec Docker

```bash
cd Docker
cp .env.exemple .env   # à faire une seule fois, puis adapter les valeurs si besoin
docker compose up --build
```

- Frontend : http://localhost:3000
- Backend (Swagger) : http://localhost:5080/swagger
- PostgreSQL : localhost:5432 (identifiants définis dans `.env`)

Les ports et identifiants sont configurables via `Docker/.env` (voir `Docker/.env.exemple` pour le détail des variables). Ce fichier `.env` n'est pas versionné (cf. `.gitignore`).

Dans Docker, le frontend est servi par nginx, qui relaie aussi les appels `/api/...` vers le backend (`Frontend/nginx.conf`) : le navigateur ne parle qu'à `http://localhost:3000`, il n'y a pas de CORS à gérer.

La base est initialisée au premier démarrage avec `BDD/Create_BDD.sql`, `BDD/Insert_BDD.sql` (jeu de démonstration), puis `Backend/Sql/007_2_tournament_creation.sql` et `Backend/Sql/008_auth.sql`. Le backend exige un secret de jetons de connexion : `JWT_KEY` dans `Docker/.env` (voir `Backend/Auth.md`, qui donne aussi les comptes de démonstration).

Ces scripts ne sont rejoués que sur un volume vide : après les avoir modifiés, repartir de zéro avec `docker compose down -v` (efface les données).

## Démarrer chaque projet en local (sans Docker)

- **Frontend** : `cd Frontend && npm install && npm run dev` (nécessite Node.js 20+). Les appels `/api` sont relayés par Vite vers `http://localhost:5080` (le backend).
- **Backend** : `cd Backend/LaTournante.Api && dotnet run` (nécessite le SDK .NET 10). Adapter la chaîne de connexion dans `appsettings.Development.json` ou via variable d'environnement `ConnectionStrings__Default` pour pointer vers une base PostgreSQL locale ou celle lancée par Docker.

## Besoins à faire plus tard

Sujet : plateforme permettant d'organiser des tournois (inscriptions, gestion des équipes/joueurs, phases de compétition, résultats). Le détail fonctionnel précis reste à affiner avec le Product Owner, mais on anticipe au minimum :

- **Gestion des utilisateurs** : inscription/connexion, rôles (organisateur, joueur/capitaine d'équipe, spectateur), authentification de l'API.
- **Gestion des tournois** : création d'un tournoi (nom, format, dates, règles), configuration du format de compétition (poules, élimination directe, etc.), inscription des équipes/joueurs à un tournoi.
- **Gestion des équipes et joueurs** : création d'équipes, ajout de joueurs, association équipe ↔ tournoi.
- **Déroulement de la compétition** : génération du calendrier des matchs, saisie des résultats, mise à jour du classement/bracket au fil du tournoi.
- **Consultation publique** : affichage des tournois en cours, classements, résultats, calendrier des matchs (côté frontend, accès en lecture sans forcément être connecté).
- **Notifications** (à confirmer) : information des participants (prochain match, résultat, changement de planning).
- **Administration** : modération/gestion des tournois et utilisateurs côté organisateur.

Ce résumé sera précisé et priorisé après validation avec le Product Owner (backlog, user stories, critères d'acceptation).
