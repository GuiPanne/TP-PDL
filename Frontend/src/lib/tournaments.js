// Petites fonctions pures qui calculent des infos à partir d'un tournoi.

import { tournaments } from '../data/tournaments'

export function getTournamentById(id) {
  return tournaments.find((t) => t.id === id)
}

export function getFeaturedTournament() {
  return tournaments.find((t) => t.featured)
}

export function getListedTournaments() {
  return tournaments.filter((t) => !t.featured)
}

export function getPlacesLeft(t, extra = 0) {
  return Math.max(t.capacity - t.registered - extra, 0)
}

export function getFillPercent(t, extra = 0) {
  return Math.round(((t.registered + extra) / t.capacity) * 100)
}

/** 'open' | 'soon' | 'full' */
export function getStatus(t) {
  if (getPlacesLeft(t) === 0) return 'full'
  return getFillPercent(t) >= 85 ? 'soon' : 'open'
}

/** « places restantes » / « place restante » (sans le nombre). */
export function placesLeftUnit(left) {
  return left > 1 ? 'places restantes' : 'place restante'
}

export function formatPlacesLeft(left) {
  return left === 0 ? 'Complet' : `${left} ${placesLeftUnit(left)}`
}

export function matchesSearch(t, query) {
  const q = query.trim().toLowerCase()
  if (!q) return true
  return `${t.title} ${t.category} ${t.location}`.toLowerCase().includes(q)
}