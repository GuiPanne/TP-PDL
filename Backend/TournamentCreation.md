# Tâche 7.2 — Créer un tournoi et générer son arbre

## Organisation du code

Le contrôleur transmet la requête au service. Les services coordonnent les étapes ;
les règles de calcul et l'écriture EF restent dans des fichiers dédiés.

| Responsabilité | Fichier dans LaTournante.Api |
| --- | --- |
| Validation de la création | Services/TournamentCreationValidator.cs |
| Création de la configuration | Services/TournamentCreationService.cs |
| Lancement et coordination des phases | Services/TournamentGenerationService.cs |
| Répartition et matchs de poule | Services/TournamentDrawBuilder.cs |
| Construction des tableaux d'élimination | Services/EliminationDrawBuilder.cs |
| Classement des qualifiés | Services/PoolStandingsCalculator.cs |
| Écriture des matchs et résolution des byes | Data/TournamentMatchWriter.cs |
| Préparation des réponses API | Services/TournamentResponseMapper.cs |
| Conversion des erreurs métier en réponses HTTP | Infrastructure/TournamentExceptionHandler.cs |

## Contrat de création

POST /api/tournaments renvoie 201 et les informations du tournoi créé. Le corps du
formulaire est accepté tel quel :

```json
{
  "name": "Mega Smash Cup",
  "description": null,
  "startsAt": "2027-06-10T13:00",
  "endsAt": null,
  "playerCount": 16,
  "hasGroups": true,
  "groupCount": 3,
  "qualifiedPerGroup": 2,
  "hasLosersBracket": false,
  "qualifierCount": 6,
  "bracketSize": 8,
  "byeCount": 2,
  "bracketTypes": ["Winner Bracket"],
  "statusLabel": "Inscriptions ouvertes",
  "isFinished": false
}
```

Le serveur recalcule qualifierCount, bracketSize, byeCount et bracketTypes.
Le statut initial est recherché en base par statusLabel, jamais par un identifiant
constant. Seul « Inscriptions ouvertes » est accepté pour la création ; est_fini
est toujours false. Les champs calculés et isFinished reçus du client sont ignorés.

La réponse contient aussi les groupes, les arbres, les joueurs connus et les places
numérotées. Les groupes et arbres sont créés en une seule transaction, sans combats
avant le lancement. Les places de la réponse ne sont pas des comptes fictifs en base.

L'extension facultative playerIds permet de préinscrire des utilisateurs existants
dans PARTICIPER, dans l'ordre des seeds 1 à N. Sans cette liste, les inscriptions
se feront par le parcours d'inscription du projet. Une liste partielle est acceptée,
dans la limite de la capacité. Les paramètres supplémentaires category, game, location,
registrationClosesAt et isPublic restent pris en charge.

## Validation

Les paramètres invalides renvoient 400 avec ValidationProblemDetails :

- Nom obligatoire, non blanc, 50 caractères maximum ; description facultative, 100 maximum.
- Début obligatoire et futur ; fin facultative strictement après le début.
- playerCount obligatoire, entier entre 2 et 512.
- Avec poules : 1 <= groupCount <= floor(playerCount / 2), et
  1 <= qualifiedPerGroup < floor(playerCount / groupCount).
  Au moins deux qualifiés au total sont nécessaires.
- Sans poules, groupCount et qualifiedPerGroup doivent être absents ou null.
- Les identifiants de joueurs fournis doivent être positifs, uniques et existants.

Une date sans décalage est interprétée en UTC, de la même manière sous Windows et
Docker. Un décalage explicite est accepté et converti en UTC avant stockage dans les
TIMESTAMP sans fuseau PostgreSQL. Le raccordement du formulaire doit donc convertir
l'heure locale si l'utilisateur souhaite exprimer un autre fuseau.

## Lancement et génération différée

POST /api/tournaments/{id}/start lance le tournoi :

- Tous les participants doivent être inscrits, avec des seeds positifs et distincts.
  Leur ordre provient de PARTICIPER.seed : le plus petit seed est le mieux classé.
- Sans poules, l'arbre complet est généré immédiatement.
- Avec poules, les joueurs sont répartis en serpentin dans Poule A, Poule B, etc.
  Chaque paire s'affronte une fois, sans deux matchs pour un joueur dans un même tour.
  Seuls les matchs de poule sont créés à ce stade.
- Le statut « En cours » est retrouvé en base. Un second appel ne duplique pas les matchs.

POST /api/tournaments/{id}/bracket génère les tableaux après les poules :

- Tous les matchs de toutes les poules doivent avoir un résultat valide. Sinon : 409.
- Classement dans une poule : victoires, différence de scores, points marqués, seed initial,
  puis identifiant pour départager une égalité persistante.
- Placement entre poules : tous les premiers avant les deuxièmes, etc. À rang égal :
  proportion de victoires, différence de scores par match et points marqués par match,
  puis seed initial et identifiant. Les ratios compensent les effectifs de poule inégaux.
- Les qualifiés sont alors connus et l'ensemble des combats éliminatoires est créé.
  Un second appel renvoie le même graphe.
- La saisie des résultats de poule reste gérée par le parcours des résultats.

Les opérations de lancement et de génération sont transactionnelles. Sur PostgreSQL,
un verrou sur le tournoi sérialise les requêtes concurrentes pour éviter les doublons.

## Byes et double élimination

La taille B est la plus petite puissance de deux >= N qualifiés ; le nombre de byes
est B - N. Exemple : 6 -> 8 places, 2 byes ; 12 -> 16 places, 4 byes.

Le placement standard répartit les têtes de série : pour 8 places,
1–8, 4–5, 2–7, 3–6. Les seeds 1 et 2 sont dans des moitiés opposées.
Pour six qualifiés, ils reçoivent les deux byes.

Un bye du premier tour principal est un vrai combat dans combat et DANS_ARBRE :
il contient un seul joueur dans JOUER, sans score. est_bye vaut true et le drapeau
j_1_gagne ou j_2_gagne correspondant est vrai : le combat est résolu sans être joué.
Le gagnant est ajouté immédiatement au combat suivant via GAGNANT_VERS, dans
slot_1 ou slot_2 selon le lien. Il n'a ni adversaire fictif ni lien PERDANT_VERS.

L'arbre principal conserve donc B - 1 combats, y compris ses byes.
Le loser bracket reçoit uniquement les perdants de vrais affrontements ; les
branches sans perdant et les matchs vides sont sautés pour conserver un graphe jouable.

Les types persistés sont exactement Winner Bracket et, si demandé, Loser Bracket.
Les finales sont rattachées au Winner Bracket, après ses tours ordinaires.
La finale de remise à zéro porte est_conditionnel=true : elle ne doit être jouée
que si le champion du loser bracket gagne la première finale. La gestion ultérieure
des résultats doit respecter cette condition et les destinations persistées.

## Base et lecture

Appliquer Sql/007_2_tournament_creation.sql après BDD/Create_BDD.sql, avant déploiement.
Le script est transactionnel et réexécutable. Il ajoute les métadonnées de tours de
poule, de finale conditionnelle et de bye, ainsi que la visibilité de la version précédente.
Les anciennes tables techniques de la première implémentation ne sont plus utilisées ;
si elles avaient été créées, elles ne sont pas supprimées.

GET /api/tournaments/open conserve le contrôle de visibilité et de date, et filtre
maintenant le statut « Inscriptions ouvertes ». Le jeu de démonstration ne contient
que des tournois « En cours » et « Terminé » : leur absence de cette liste reste normale.
Un tournoi public futur nouvellement créé apparaît dans la liste, puis en sort au lancement.

Backend/Dockerfile copie les deux projets avant dotnet restore LaTournante.sln.
Le build s'effectue avec le contexte Backend :
docker build -f Backend/Dockerfile Backend

## Vérifications

dotnet test Backend/LaTournante.sln

Les tests couvrent le contrat HTTP, les validations, le rollback, les calculs de byes
pour 2/3/5/6/8/12/16/24/32 qualifiés, leur attribution aux seeds 1 et 2 à six qualifiés,
l'avance automatique en base, l'absence de perdant pour les byes, la génération après
les résultats de poule, l'idempotence et des simulations de 2 à 64 participants.
