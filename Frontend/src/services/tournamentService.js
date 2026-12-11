// Appels liés aux tournois. Les pages et les hooks passent par ici : aucun fetch ailleurs.
//
// Routes du backend (TournamentsController) :
//   GET  /api/tournaments                tous les tournois publics, quel que soit leur statut
//   GET  /api/tournaments/{id}           détail d'un tournoi (404 s'il n'existe pas)
//   GET  /api/tournaments/me/upcoming    (connecté) mes tournois à venir : inscrit, pas encore lancés, du plus proche au plus lointain
//   POST /api/tournaments                création, renvoie 201 (400 si le corps est invalide)
//   POST /api/tournaments/{id}/start     lance le tournoi : génère les poules, ou l'arbre sans poules
//   POST /api/tournaments/{id}/bracket   génère l'arbre après les poules (409 s'il reste des matchs à jouer)
//   GET  /api/tournaments/{id}/players   [{ "userId": 1, "pseudo": "Alice_Vador", "seed": 1, "isFictional": false }]
//   POST /api/tournaments/{id}/fictional-players          (admin) { "pseudos": [...] } → 201 liste des inscrits ;
//        erreurs par pseudo sous les clés « Pseudos[i] » (400 invalide, 409 déjà pris)
//   DELETE /api/tournaments/{id}/fictional-players/{userId} (admin) → 204
//   GET  /api/tournaments/fictional-players/suggestions?count=N (admin) → pseudos libres sur tout le site

import { toCreateRequest, toTournament } from './mappers'
import { request } from './http'

export async function getTournaments(signal) {
  const tournaments = await request('/api/tournaments', { signal })
  return tournaments.map(toTournament)
}

/** Tournois à venir du joueur connecté (identifié par son jeton). */
export async function getMyUpcomingTournaments(signal) {
  const tournaments = await request('/api/tournaments/me/upcoming', { signal })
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

/** Démonstration : inscrit des joueurs fictifs (un par pseudo). Renvoie la liste des inscrits à jour. */
export const addFictionalPlayers = (id, pseudos) =>
  request(`/api/tournaments/${id}/fictional-players`, { method: 'POST', body: { pseudos } })

export const removeFictionalPlayer = (id, userId) =>
  request(`/api/tournaments/${id}/fictional-players/${userId}`, { method: 'DELETE' })

/** `count` pseudos libres (aucun compte du site ne les utilise), à proposer pour des joueurs fictifs. */
export const getFictionalSuggestions = (count) =>
  request(`/api/tournaments/fictional-players/suggestions?count=${count}`)