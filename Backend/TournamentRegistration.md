# Tâche 2.2 — Inscription d'un joueur à un tournoi

## POST /api/tournaments/{id}/participants

Le joueur connecté rejoint le tournoi. Il est identifié par son **jeton** (`Authorization: Bearer ...`),
jamais par le corps de la requête : on ne peut pas inscrire quelqu'un d'autre. Pas de corps à envoyer.

201 :

```json
{ "tournamentId": 3, "userId": 26, "seed": 1, "registeredCount": 1, "playerCount": 8 }
```

`seed` est la place du joueur (1 pour le premier inscrit, puis 2, 3…). Le lancement exige exactement
`playerCount` inscrits avec des seeds distincts : une fois le tournoi complet, l'administrateur peut le lancer.

| Code | Cas | Message (`errors`) |
|---|---|---|
| 401 | pas de jeton, ou jeton invalide | — |
| 404 | tournoi inexistant ou privé | « Tournoi introuvable. » |
| 404 | le compte du jeton n'existe plus (ou est un invité) | « Compte introuvable. » |
| 409 | statut différent de « Inscriptions ouvertes », ou tournoi terminé | « Les inscriptions de ce tournoi sont closes. » |
| 409 | date limite d'inscription (`date_cloture_inscriptions`) passée | « La date limite d'inscription est passée. » |
| 409 | date de début passée | « Le tournoi a déjà commencé. » |
| 409 | joueur déjà inscrit | « Tu es déjà inscrit à ce tournoi. » |
| 409 | `playerCount` inscrits atteints | « Le tournoi est complet. » |

Les erreurs ont le même format `ValidationProblemDetails` que la création de tournoi.

## Concurrence

L'inscription se fait dans une transaction qui verrouille la ligne du tournoi (`SELECT ... FOR UPDATE`, comme
le lancement). Deux inscriptions simultanées passent donc l'une après l'autre : la capacité n'est jamais dépassée
et deux joueurs n'obtiennent jamais le même seed. La clé primaire de `participer` empêche en plus les doublons.

## GET /api/tournaments/{id}/players

Liste publique des inscrits (pas besoin d'être connecté), par seed croissant :

```json
[
  { "userId": 1, "pseudo": "Alice_Vador", "seed": 1 },
  { "userId": 2, "pseudo": "BobTheSlayer", "seed": 2 }
]
```

Seuls l'identifiant, le pseudo et le seed sont exposés : jamais l'e-mail ni les informations de compte.
Liste vide si personne n'est inscrit ; 404 si le tournoi n'existe pas ou est privé.

## Pas encore fait

- Se désinscrire (`DELETE /api/tournaments/{id}/participants`).
- Le bouton « S'inscrire au tournoi » du front n'appelle pas encore la route d'inscription.
