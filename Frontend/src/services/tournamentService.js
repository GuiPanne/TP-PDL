// Appels liés aux tournois. Les pages et les hooks passent par ici : aucun fetch ailleurs.
//
// Routes du backend (TournamentsController) :
//   GET  /api/tournaments                tous les tournois publics, quel que soit leur statut
//   GET  /api/tournaments/{id}           détail d'un tournoi (404 s'il n'existe pas)
//   POST /api/tournaments                création, renvoie 201 (400 si le corps est invalide)
//   POST /api/tournaments/{id}/start     lance le tournoi : génère les poules, ou l'arbre sans poules
//   POST /api/tournaments/{id}/bracket   génère l'arbre après les poules (409 s'il reste des matchs à jouer)
//
// Route que le backend doit encore fournir (contrat défini par le front) :
//   GET  /api/tournaments/{id}/players   [{ "userId": 1, "pseudo": "Alice_Vador", "seed": 1 }]

import { toCreateRequest, toTournament } from './mappers'
import { request } from './http'

export async function getTournaments(signal) {
  const tournaments = await request('/api/tournaments', { signal })
  return tournaments.map(toTournament)
}

export async function getTournament(id, signal) {
  return toTournament(await request(`/api/tournaments/${id}`, { signal }))
}

export async function createTournament(payload) {
  return toTournament(await request('/api/tournaments', { method: 'POST', body: toCreateRequest(payload) }))
}

export const startTournament = (id) => request(`/api/tournaments/${id}/start`, { method: 'POST' })

export const generateBracket = (id) => request(`/api/tournaments/${id}/bracket`, { method: 'POST' })

export const getTournamentPlayers = (id, signal) => request(`/api/tournaments/${id}/players`, { signal })
