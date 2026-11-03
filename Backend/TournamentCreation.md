# Tâche 7.2 — Création d'un tournoi

`POST /api/tournaments` enregistre le tournoi, ses joueurs et son tirage complet.
La réponse `201` contient les identifiants persistés, les joueurs avec leurs seeds,
les poules et les matchs de chaque arbre. Les erreurs de paramètres renvoient `400`
avec un objet `ValidationProblemDetails`. Un statut initial absent en base renvoie `409`.

## Préparation de la base

Appliquer [Sql/007_2_tournament_creation.sql](Sql/007_2_tournament_creation.sql) sur la
base PostgreSQL existante, après `BDD/Create_BDD.sql`, avant de déployer le backend.
Ce script transactionnel et réexécutable ajoute la visibilité publique, les tours de poule, le drapeau de
finale conditionnelle et les destinations des qualifiés de poule. Il conserve les données.

Le statut `Inscriptions ouvertes` doit exister dans `statut` (fourni par le jeu de
données du projet). Les utilisateurs inscrits ou invités doivent déjà exister dans
`utilisateur` : cet endpoint ne crée pas de comptes.

## Exemple

```json
{
  "name": "Coupe de novembre",
  "description": "Poules puis double élimination",
  "startsAt": "2026-11-20T14:00:00+01:00",
  "endsAt": "2026-11-20T20:00:00+01:00",
  "registrationClosesAt": "2026-11-19T20:00:00+01:00",
  "category": "E-sport",
  "game": "Super Smash Bros",
  "location": "Salle A",
  "playerCount": 8,
  "playerIds": [1, 2, 3, 4, 5, 6, 7, 8],
  "hasGroups": true,
  "groupCount": 2,
  "qualifiedPerGroup": 2,
  "hasLosersBracket": true,
  "isPublic": true
}
```

Pour une élimination directe sans poules, envoyer `hasGroups: false` et omettre
`groupCount` et `qualifiedPerGroup`. `hasLosersBracket: false` produit un
seul tableau principal. `playerCount` est la capacité prévue. `playerIds` est facultatif :
sans joueurs inscrits, le tirage contient des places numérotées (`seed`) persistées dans
`place_tournoi` et `seed_vers`. Aucun compte fictif n'est créé. Si `playerCount` est omis,
il est déduit de la liste des joueurs. Une liste partielle affecte les premiers seeds ;
les autres places attendent l'inscription des joueurs. Leur affectation ultérieure
relève de l'endpoint d'inscription, qui devra remplir les poules et matchs concernés.

Les noms `playerCount`, `groupCount`, `qualifiedPerGroup`, `hasGroups` et
`hasLosersBracket` suivent le formulaire de création présent sur `dev`. Les champs
calculés du formulaire (`qualifierCount`, `bracketSize`, `byeCount`, `bracketTypes`,
`statusLabel`, `isFinished`) ne sont pas des paramètres métier : le serveur les déduit.
`isPublic` vaut `true` par défaut. Il est indépendant du statut d'avancement : les
GET publics filtrent `est_public`, et non le libellé de statut. La migration conserve
la règle d'accès antérieure pour les données existantes : seules les lignes dont
le statut était `Public` sont rendues publiques. Les autres restent privées jusqu'à
ce que leur visibilité soit renseignée. Une visibilité déjà définie est conservée.

## Règles métier

- Entre 2 et 512 places. Les joueurs connus ont des identifiants existants, positifs
  et sans doublon. La liste ne dépasse pas la capacité ; son ordre définit leurs seeds.
- Nom de 1 à 50 caractères, description de 500 caractères maximum. Catégorie et
  jeu : 50 caractères maximum ; lieu : 100 caractères maximum.
- Début futur obligatoire, fin facultative strictement après le début et clôture
  facultative au plus tard au début. Les dates reçues avec un fuseau sont converties
  en UTC avant stockage dans les colonnes PostgreSQL `TIMESTAMP`.
  Lors du raccordement du formulaire `datetime-local`, envoyer une date ISO avec
  `Z` ou un décalage explicite afin de conserver le fuseau choisi par l'utilisateur.
- Les poules A, B, C… sont équilibrées par répartition en serpentin des seeds.
  Chaque poule contient au moins deux joueurs. Chaque paire s'affronte une fois ;
  un joueur ne dispute pas deux matchs dans un même tour de poule. Un effectif
  impair bénéficie d'une exemption à chaque tour.
- Le nombre de qualifiés par poule est identique, strictement inférieur à l'effectif
  de la plus petite poule, avec au moins deux qualifiés au total. Les non-qualifiés
  sont éliminés avant les tableaux. Le loser bracket concerne la phase éliminatoire.
- Les qualifiés sont ordonnés par rang puis par poule. Les places de l'arbre suivent
  l'ordre usuel des seeds (1 contre 8, 4 contre 5… pour huit places). Une nouvelle
  rencontre entre joueurs d'une même poule reste possible en phase éliminatoire.
- Si l'effectif n'est pas une puissance de deux, les meilleurs seeds reçoivent une
  exemption. Les exemptions transmettent la source du joueur sans faux combat et
  sans compter de défaite. Un tableau simple contient N−1 matchs.
- En double élimination, une première défaite dans le tableau principal envoie
  vers le loser bracket ; une seconde élimine le joueur. Les vainqueurs des deux
  tableaux se rencontrent en grande finale. La finale de remise à zéro, marquée
  `isConditional: true`, doit être jouée **uniquement si le champion du loser bracket
  gagne la première finale**. Elle ne doit pas être jouée dans les autres cas.
  Le graphe contient 2N−1 matchs, dont cette finale facultative.
- Les matchs à venir n'ont ni joueurs inventés, ni score, ni résultat. Chaque place
  indique sa source : `player` (identité connue), `seed` (place encore libre), `group`
  avec rang, `winner` ou `loser` avec identifiant de match. Les sources sont persistées
  dans `jouer`, `seed_vers`, `qualifie_vers`, `gagnant_vers` et `perdant_vers`.
  Les qualifiés réels dépendront des classements de poule.
- Toute la création est enregistrée par un seul `SaveChanges` transactionnel.
  Une erreur d'écriture ne laisse aucun tournoi ou tirage partiel.

La saisie des résultats, le classement des poules (y compris les égalités), le
remplissage des places futures et le déclenchement de la finale conditionnelle
relèvent du traitement des résultats. Ce POST prépare et persiste leurs destinations.
Les horaires individuels restent non définis tant qu'aucune durée de match n'est fournie.

L'authentification et le lien organisateur ne sont pas présents dans le modèle actuel.
La route s'intègre au mécanisme d'accès existant du backend.

## Vérification

`dotnet test Backend/LaTournante.sln`

Les tests HTTP utilisent SQLite avec contraintes relationnelles pour contrôler la
persistance et le rollback. Les simulations parcourent les tableaux de 2 à 64 joueurs,
y compris les effectifs non puissances de deux et les deux issues de grande finale.
Une vérification a également été exécutée sur PostgreSQL 16 à partir du schéma et du
jeu de données du dépôt : migration appliquée deux fois, POST de 24 joueurs en trois
poules, six qualifiés et 95 matchs avec double élimination, puis lecture par les GET
publics. Un second POST sans joueurs inscrits a également créé 16 places libres,
quatre poules, 39 matchs et leurs sources persistées. La migration reste à appliquer
dans l'environnement de déploiement.
