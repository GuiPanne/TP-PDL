// Appels liés au déroulé d'un tournoi. Le front ne calcule rien : c'est le backend qui répartit les
// poules, génère l'arbre et fait avancer les joueurs de match en match. Contrat attendu :
//
// GET  /api/tournaments/{id}/matches
//   {
//     "status": "Inscriptions ouvertes" | "En cours" | "Terminé",
//     "isFinished": false,
//     "champion": { "userId": 1, "pseudo": "Alice_Vador" } | null,
//     "groups": [                                   // vide s'il n'y a pas de poules
//       { "name": "Poule A",
//         "standings": [{ "userId": 1, "pseudo": "Alice_Vador", "played": 3, "wins": 2, "qualified": true }] }
//     ],
//     "matches": [                                  // vide tant que le tournoi n'est pas lancé
//       { "id": 9,
//         "stage": "group" | "winners" | "losers",  // poule, Winner Bracket, Loser Bracket
//         "groupName": "Poule A" | null,
//         "round": 1 | null, "position": 1 | null,  // DANS_ARBRE (null pour un match de poule)
//         "playedAt": "2026-06-10T13:30:00" | null,
//         "winnerSlot": 1 | 2 | null,               // j_1_gagne / j_2_gagne
//         "players": [{ "slot": 1, "userId": 1, "pseudo": "Alice_Vador", "score": 3 | null }],  // JOUER (0, 1 ou 2)
//         "winnerGoesTo": { "matchId": 12, "slot": 1 } | null,   // GAGNANT_VERS
//         "loserGoesTo": { "matchId": 15, "slot": 2 } | null }   // PERDANT_VERS
//     ]
//   }
//   404 si le tournoi n'existe pas.
//
// POST /api/tournaments/{id}/start        (administrateur) lance le tournoi ; 204 ou 200.
// POST /api/matches/{matchId}/result      (administrateur) body { "winnerUserId": 1 } ; 204 ou 200.
//   400 si le match n'est pas prêt (il manque un joueur) ou déjà joué.
//
// Après chaque action, le front relit la liste des matchs : le back a pu faire avancer d'autres matchs.

import { request } from './http.js'

export const getTournamentRun = (tournamentId, signal) =>
  request(`/api/tournaments/${tournamentId}/matches`, { signal })

export const startTournament = (tournamentId) =>
  request(`/api/tournaments/${tournamentId}/start`, { method: 'POST' })

export const setMatchWinner = (matchId, winnerUserId) =>
  request(`/api/matches/${matchId}/result`, { method: 'POST', body: { winnerUserId } })
