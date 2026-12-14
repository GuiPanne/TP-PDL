// Appels liés aux tournois. Les pages et les hooks passent par ici : aucun fetch ailleurs.
//
// Routes du backend (TournamentsController) :
//   GET  /api/tournaments                tous les tournois publics, quel que soit leur statut
//   GET  /api/tournaments/{id}           détail d'un tournoi (404 s'il n'existe pas, ou s'il est privé et pas à toi)
//   GET  /api/tournaments/me/upcoming    (connecté) mes tournois à venir : inscrit, pas encore lancés, du plus proche au plus lointain
//   POST /api/tournaments                (connecté) création, renvoie 201 ; le compte devient l'organisateur
//   POST /api/tournaments/{id}/start     (organisateur) lance le tournoi : génère les poules, ou l'arbre sans poules
//   POST /api/tournaments/{id}/bracket   (organisateur) génère l'arbre après les poules (409 s'il reste des matchs)
//   GET  /api/tournaments/{id}/players   [{ "userId": 1, "pseudo": "Alice_Vador", "seed": 1, "isFictional": false }]
//   POST   /api/tournaments/{id}/participants  (connecté) s'inscrire → 201 { seed, registeredCount, ... }
//   DELETE /api/tournaments/{id}/participants  (connecté) se désinscrire → 204 (409 si les inscriptions sont closes)
//   GET  /api/tournaments/user/{userId}  (ce compte ou admin) tournois où il est inscrit, avec seed et finalRank
//   GET  /api/tournaments/created        (connecté) tournois créés par le compte, privés compris
//   POST /api/tournaments/{id}/fictional-players          (organisateur) { "pseudos": [...] } → 201 liste des inscrits ;
//        erreurs par pseudo sous les clés « Pseudos[i] » (400 invalide, 409 déjà pris)
//   DELETE /api/tournaments/{id}/fictional-players/{userId} (organisateur) → 204
//   GET  /api/tournaments/fictional-players/suggestions?count=N (connecté) → pseudos libres sur tout le site
//
// « organisateur » : le compte qui a créé le tournoi, ou un administrateur.

import { toCreateRequest, toHistoryEntry, toTournament } from './mappers'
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

/** Tournois créés par le compte connecté, privés et terminés compris. */
export async function getMyCreatedTournaments(signal) {
  const tournaments = await request('/api/tournaments/created', { signal })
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

/** Inscrit le compte connecté (identifié par son jeton). */
export const joinTournament = (id) => request(`/api/tournaments/${id}/participants`, { method: 'POST' })

/** Désinscrit le compte connecté, tant que les inscriptions sont ouvertes. */
export const leaveTournament = (id) => request(`/api/tournaments/${id}/participants`, { method: 'DELETE' })

/** Tournois auxquels ce compte est inscrit, au format de la page « Mes tournois ». */
export async function getUserHistory(userId, signal) {
  const tournaments = await request(`/api/tournaments/user/${userId}`, { signal })
  return tournaments.map(toHistoryEntry)
}

/** Démonstration : inscrit des joueurs fictifs (un par pseudo). Renvoie la liste des inscrits à jour. */
export const addFictionalPlayers = (id, pseudos) =>
  request(`/api/tournaments/${id}/fictional-players`, { method: 'POST', body: { pseudos } })

export const removeFictionalPlayer = (id, userId) =>
  request(`/api/tournaments/${id}/fictional-players/${userId}`, { method: 'DELETE' })

/** `count` pseudos libres (aucun compte du site ne les utilise), à proposer pour des joueurs fictifs. */
export const getFictionalSuggestions = (count) =>
  request(`/api/tournaments/fictional-players/suggestions?count=${count}`)