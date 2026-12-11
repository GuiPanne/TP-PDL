// Appels liés aux joueurs. Les pages et les hooks passent par ici : aucun fetch ailleurs.
//
// Route du backend (UsersController) :
//   GET /api/users/{id}/profile   (connecté) profil et historique d'un joueur (404 s'il n'existe pas)
//     { "id": 4, "pseudo": "Alice", "isFictional": false,
//       "history": [{ "tournamentId": 2, "name": "...", "category": null, "startsAt": "2026-11-09T18:00:00",
//                     "playerCount": 16, "seed": 3, "finalRank": 2, "state": "finished" }] }
//     state : « finished », « ongoing » (en cours) ou « upcoming » (à venir). Les autres joueurs ne voient que les
//     tournois terminés ; un joueur voit aussi les siens à venir et en cours.

import { parseApiDate } from '../lib/dates'
import { request } from './http'

/** Entrée d'historique, à la forme attendue par HistoryItem (voir hooks/useUserHistory.js). */
function toHistoryEntry(dto) {
  return {
    id: dto.tournamentId,
    tournamentId: dto.tournamentId,
    name: dto.name,
    category: dto.category ?? null,
    date: parseApiDate(dto.startsAt),
    playerCount: dto.playerCount,
    seed: dto.seed ?? null,
    finalRank: dto.finalRank ?? null,
    status: dto.state,
  }
}

export async function getPlayerProfile(id, signal) {
  const dto = await request(`/api/users/${id}/profile`, { signal })
  return { id: dto.id, pseudo: dto.pseudo, isFictional: dto.isFictional, history: dto.history.map(toHistoryEntry) }
}
