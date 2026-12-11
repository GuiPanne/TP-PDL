// Transforme les réponses de l'API en objets prêts pour l'affichage, et les formulaires en corps de requête.
// Les pages ne manipulent jamais un DTO brut : si l'API change, seul ce fichier bouge.

import { parseApiDate, toUtcIso } from '../lib/dates'

/**
 * Tournoi renvoyé par GET /api/tournaments, GET /api/tournaments/{id} ou POST /api/tournaments.
 *
 * Champs toujours présents : id, title, description, startsAt, endsAt, capacity (nb_joueurs), status,
 * isFinished, hasGroups, hasLosersBracket. Sans statut dans la réponse, on considère le tournoi
 * « Inscriptions ouvertes ».
 * Champs facultatifs (null tant que l'API ne les renvoie pas) : gameId et game (nom du jeu, table Jeu),
 * location, registered (nombre d'inscrits), registrationDeadline.
 */
export function toTournament(dto) {
  return {
    id: dto.id,
    title: dto.name,
    description: dto.description ?? null,
    startsAt: parseApiDate(dto.startsAt),
    endsAt: parseApiDate(dto.endsAt),
    capacity: dto.playerCount,
    status: dto.status ?? 'Inscriptions ouvertes',
    isFinished: dto.isFinished ?? false,
    hasGroups: dto.hasGroups ?? false,
    hasLosersBracket: dto.hasLosersBracket ?? false,
    gameId: dto.gameId ?? null,
    game: dto.game ?? null,
    location: dto.location ?? null,
    registered: dto.registeredCount ?? null,
    registrationDeadline: parseApiDate(dto.registrationClosesAt),
  }
}

/** Corps de POST /api/tournaments à partir du résultat de toPayload (lib/tournamentForm.js). */
export function toCreateRequest(payload) {
  return {
    name: payload.name,
    description: payload.description,
    // Le formulaire donne une heure locale ; l'API stocke de l'UTC.
    startsAt: toUtcIso(payload.startsAt),
    endsAt: toUtcIso(payload.endsAt),
    playerCount: payload.playerCount,
    gameId: payload.gameId,
    hasGroups: payload.hasGroups,
    groupCount: payload.groupCount,
    qualifiedPerGroup: payload.qualifiedPerGroup,
    hasLosersBracket: payload.hasLosersBracket,
    // Le serveur recalcule qualifiers, taille d'arbre, byes et types d'arbre.
    statusLabel: payload.statusLabel,
  }
}

/** Utilisateur renvoyé par GET /api/auth/me (et dans la réponse de connexion). */
export function toUser(dto) {
  return { id: dto.id, pseudo: dto.pseudo, email: dto.email ?? null, isAdmin: dto.isAdmin }
}

/** Réponse de POST /api/auth/login ou /register : le jeton, sa date d'expiration et l'utilisateur. */
export function toSession(dto) {
  return { token: dto.accessToken, expiresAt: dto.expiresAt, user: toUser(dto.user) }
}

/** Jeu renvoyé par GET /api/games. */
export function toGame(dto) {
  return { id: dto.id, name: dto.name }
}
