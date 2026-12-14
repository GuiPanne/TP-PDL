# Tâche 1.2 — Inscription et connexion des utilisateurs

## Décisions

- **Session** : jeton JWT (HS256) renvoyé au client, qui le renvoie dans l'en-tête `Authorization: Bearer <jeton>`.
- **Identifiant de connexion** : le **pseudo**, unique sans tenir compte de la casse. L'e-mail est aussi unique.
- **Mot de passe** : haché avec bcrypt (coût 12 par défaut), jamais stocké ni renvoyé en clair.
- **Rôles** : colonne `utilisateur.est_admin` (faux par défaut). L'inscription crée toujours un joueur ordinaire,
  quoi que contienne la requête. Les comptes administrateurs sont créés en base.

## Contrat

### POST /api/auth/register

```json
{ "pseudo": "NovaStrike", "email": "nova@example.com", "password": "MotDePasse123" }
```

201 : le compte est créé et connecté.

```json
{
  "accessToken": "eyJhbGciOi...",
  "expiresAt": "2026-11-04T01:20:00+00:00",
  "user": { "id": 25, "pseudo": "NovaStrike", "email": "nova@example.com", "isAdmin": false }
}
```

Règles (identiques à `Frontend/src/lib/authForm.js`) :

| Champ | Règle |
|---|---|
| `pseudo` | 3 à 50 caractères, lettres, chiffres, `_`, `-`, `.` ; espaces autour retirés |
| `email` | obligatoire, 50 caractères maximum, de la forme `x@y.z` ; enregistré en minuscules |
| `password` | 8 caractères minimum, 72 **octets** maximum (limite de bcrypt : un refus vaut mieux qu'une troncature silencieuse) |

- 400 : champ invalide, tous les champs fautifs sont listés d'un coup.
- 409 : pseudo ou e-mail déjà pris (comparaison insensible à la casse).

### POST /api/auth/login

```json
{ "pseudo": "NovaStrike", "password": "MotDePasse123" }
```

200 : même réponse que l'inscription. Le pseudo est insensible à la casse.

- 400 : pseudo ou mot de passe absent.
- 401 : pseudo inconnu, mauvais mot de passe, compte invité ou hash illisible. **Le message est identique dans tous
  ces cas** (« Pseudo ou mot de passe incorrect. ») pour ne pas révéler quels comptes existent. Un pseudo inconnu
  déclenche quand même un calcul bcrypt, afin que le temps de réponse ne le trahisse pas.

### GET /api/auth/me

Exige un jeton. 200 : `{ "id": 25, "pseudo": "NovaStrike", "email": "...", "isAdmin": false }`.
401 : jeton absent, falsifié, expiré, ou compte supprimé depuis son émission.

### Format des erreurs

400, 401 et 409 renvoient un `ValidationProblemDetails`, comme la création de tournoi :

```json
{ "title": "Ce compte existe déjà.", "status": 409, "errors": { "Pseudo": ["Ce pseudo est déjà utilisé."] } }
```

Pour une 401 de connexion, la clé est `Credentials`. Le front peut afficher le premier message de `errors`.

## Jeton

Claims : `sub` (identifiant de l'utilisateur), `name` (pseudo), `role` (`admin` ou `user`), `iss`, `aud`, `iat`, `nbf`, `exp`.
Durée de vie : 480 minutes (`Jwt:ExpiresMinutes`). Il n'y a pas de jeton de rafraîchissement : à l'expiration, il faut se reconnecter.
Le rôle est celui de l'émission : retirer le droit administrateur à quelqu'un ne prend effet qu'à l'expiration de son jeton.

## Routes protégées

| Route | Accès |
|---|---|
| `POST /api/tournaments` | administrateur |
| `POST /api/tournaments/{id}/start` | administrateur |
| `POST /api/tournaments/{id}/bracket` | administrateur |
| `GET /api/auth/me` | utilisateur connecté |
| les autres (`GET /api/tournaments/...`, inscription, connexion) | public |

Sans jeton valide : 401. Avec le jeton d'un simple joueur : 403.

**Changement cassant** : ces trois `POST` répondaient avant à tout le monde. Le front doit désormais envoyer le jeton.

## Base de données

Appliquer `Sql/008_auth.sql` après `BDD/Create_BDD.sql`, `BDD/Insert_BDD.sql` et `Sql/007_2_tournament_creation.sql`.
Le script est transactionnel et réexécutable. Il :

- ajoute `est_admin` (faux par défaut) ;
- rend `est_invite` non nul (faux par défaut) ;
- crée les index uniques `lower(pseudo)` et `lower(email)` ;
- remplace les hashs factices du jeu de démonstration par un vrai hash bcrypt ;
- crée un administrateur de démonstration.

### Comptes de démonstration

| Pseudo | Mot de passe | Rôle |
|---|---|---|
| `Admin` | `admin` | administrateur |
| `Alice_Vador`, `BobTheSlayer`, … (les 24 joueurs du jeu de démonstration) | `Demo1234!` | joueur |

Exception : les joueurs marqués invités (`est_invite`) n'ont pas de compte et ne peuvent pas se connecter.

> Ces mots de passe sont publics (et celui de l'administrateur est volontairement trivial). Supprimer ou remplacer ces comptes avant tout déploiement réel.
>
> Le script crée l'administrateur seulement s'il n'existe pas : sur une base déjà initialisée avec l'ancien mot de passe (`Admin1234!`), le changer à la main ou repartir d'une base vide (`docker compose down -v`).

## Configuration

| Clé | Rôle | Valeur par défaut |
|---|---|---|
| `Jwt:Key` | secret de signature, **32 caractères minimum, obligatoire** | aucune (`appsettings.Development.json` en fournit une pour `dotnet run`) |
| `Jwt:Issuer`, `Jwt:Audience` | émetteur et audience du jeton | `LaTournante` |
| `Jwt:ExpiresMinutes` | durée de vie du jeton | 480 |
| `PasswordHashing:WorkFactor` | coût bcrypt | 12 |

Le secret ne doit **jamais** être dans le dépôt en dehors de la valeur d'exemple de développement. En Docker il vient de
la variable `JWT_KEY` de `Docker/.env`, transmise à l'API sous le nom `Jwt__Key`. Sans secret valide l'API refuse de démarrer.

Dans Swagger (en développement), le bouton **Authorize** accepte le jeton renvoyé par la connexion.

## Ce qui n'est pas fait

- Limitation des tentatives de connexion (protection contre le brute force). Derrière nginx, il faudrait d'abord
  relayer l'adresse réelle du client, sinon tous les utilisateurs partageraient la même limite.
- Jeton de rafraîchissement, déconnexion côté serveur, changement ou réinitialisation du mot de passe.
- Création ou retrait de droits administrateur par l'API : aujourd'hui, uniquement en base.
- HTTPS : en HTTP simple, le mot de passe et le jeton circulent en clair. Un déploiement réel doit être en HTTPS.

## Vérifications

`dotnet test Backend/LaTournante.sln` : `AuthEndpointTests` couvre l'inscription (validations, doublons, hash
stocké, drapeau administrateur ignoré), la connexion (pseudo insensible à la casse, erreur identique, invités et
hashs factices), `/api/auth/me` (jeton falsifié, expiré, signé avec une autre clé, compte supprimé), le contenu du
jeton et la protection des routes administrateur.
