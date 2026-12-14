# Démonstration — joueurs fictifs et déroulé d'un tournoi

Pour montrer le déroulé complet d'un tournoi sans vrais inscrits, l'administrateur remplit les places avec des
**joueurs fictifs**, lance le tournoi, puis désigne le vainqueur de chaque match jusqu'au champion.

## Joueurs fictifs

Un joueur fictif est un compte **invité** (`utilisateur.est_invite = true`) : sans e-mail ni mot de passe, il ne peut
pas se connecter. Il est créé pour un tournoi, inscrit dans `participer` avec le seed suivant, et supprimé quand on
le retire. Son pseudo suit les règles de l'inscription (3 à 50 caractères, lettres, chiffres, `_`, `-`, `.`) et reste
**unique sur tout le site**, comptes réels compris.

### POST /api/tournaments/{id}/fictional-players — administrateur

```json
{ "pseudos": ["NovaStrike", "Kaori", "Zeph"] }
```

201 : la liste des inscrits à jour (comme `GET /players`), où chaque joueur porte `isFictional`.

- 400 : liste vide, pseudo invalide ou en double dans la liste. Erreur par pseudo sous la clé `Pseudos[i]`.
- 409 : pseudo déjà pris (`Pseudos[i]`), plus de pseudos que de places libres, ou inscriptions closes.

### DELETE /api/tournaments/{id}/fictional-players/{userId} — administrateur

204. Possible seulement avant le lancement. Les seeds suivants sont renumérotés (le lancement exige 1..N sans trou).
409 si le joueur est un vrai compte ou si les inscriptions sont closes ; 404 s'il n'est pas inscrit.

### GET /api/tournaments/{id}/players

Chaque inscrit a maintenant `isFictional` : `{ "userId", "pseudo", "seed", "isFictional" }`.

## Déroulé

### GET /api/tournaments/{id}/matches — public

Le contrat est celui que le front attendait déjà (`Frontend/src/services/matchService.js`) :
statut, `isFinished`, `champion`, poules avec leur classement, et tous les matchs.

- `stage` : `group`, `winners` (Winner Bracket, finales comprises) ou `losers` (Loser Bracket).
- `winnerSlot` : 1 ou 2 une fois le vainqueur désigné.
- `winnerGoesTo` / `loserGoesTo` : match suivant et place, lus dans `gagnant_vers` et `perdant_vers`.
- `isBye` : qualifié d'office au premier tour.
- `isConditional` : finale décisive. Elle n'apparaît que si elle doit être jouée.
- Classement des poules : victoires, puis seed (les matchs se jouent sans score). Les premiers sont `qualified`.

Liste vide avant le lancement ; 404 si le tournoi n'existe pas ou est privé.

### POST /api/matches/{id}/result — administrateur

```json
{ "winnerUserId": 12 }
```

204. Le gagnant et le perdant sont placés dans leurs matchs suivants. Un bye qui reçoit son joueur est résolu
d'office. Les matchs de poule n'ont pas de suite : une fois toutes les poules jouées, l'administrateur génère
l'arbre avec `POST /api/tournaments/{id}/bracket`.

**Grande finale avec loser bracket** : si le champion du tableau gagnant (place 1) gagne la première finale, le
tournoi s'arrête. Si le champion du loser bracket la gagne, la finale décisive est jouée.

À la fin : `est_fini = true`, statut « Terminé », `classement_final` 1 pour le champion et 2 pour le finaliste.

- 400 : vainqueur absent ou qui ne joue pas ce match.
- 404 : match inconnu.
- 409 : tournoi pas en cours ou terminé, match déjà joué, ou match qui attend encore un joueur.

La saisie verrouille le tournoi (`SELECT ... FOR UPDATE`) : deux résultats simultanés ne se marchent pas dessus.

## Scénario de démonstration

1. Se connecter en administrateur (`Admin` / `admin`) et créer un tournoi.
2. Sur la page du tournoi, section Inscrits : « Remplir les places », ajuster les pseudos, valider.
3. Section Déroulé : « Lancer le tournoi ».
4. Cliquer chaque match « À jouer » pour désigner le vainqueur. Avec des poules : « Générer le tableau » une fois
   les poules finies.
5. Jusqu'au champion.

## Vérifications

`DemoTournamentEndpointTests` : ajout, validations et retrait des joueurs fictifs, connexion refusée, saisie des
résultats, progression gagnant/perdant, et une simulation complète de 2 à 16 joueurs (byes, poules, loser
bracket, finale décisive jouée ou non).

## Pas fait

- Annuler un résultat déjà saisi.
- Saisie des scores (seul le vainqueur est désigné).
- `classement_final` au-delà des deux premiers.
