// Petites fonctions pures qui calculent des infos à partir d'un tournoi (voir services/mappers.js).
// `registered` (nombre d'inscrits) est facultatif : tant que l'API ne le renvoie pas, il vaut null.

import { formatDayTime } from './dates'

const normalize = (text) => text.trim().toLowerCase()

/** Le tournoi est lancé (en cours ou terminé) : plus d'inscriptions, les matchs existent. */
export function isStarted(t) {
  return t.isFinished || ['en cours', 'terminé'].includes(normalize(t.status))
}

/** Tournois pas encore lancés, du plus proche au plus lointain (sans date en dernier). */
export function getUpcoming(tournaments) {
  const time = (t) => t.startsAt?.getTime() ?? Infinity
  return tournaments.filter((t) => !isStarted(t)).sort((a, b) => time(a) - time(b) || a.title.localeCompare(b.title))
}

/** Places libres, ou null si on ne connaît pas le nombre d'inscrits. */
export function getPlacesLeft(t, extra = 0) {
  if (t.registered === null) return null
  return Math.max(t.capacity - t.registered - extra, 0)
}

/** Remplissage en %, ou null si on ne connaît pas le nombre d'inscrits. */
export function getFillPercent(t, extra = 0) {
  if (t.registered === null) return null
  return Math.round(((t.registered + extra) / t.capacity) * 100)
}

/** 'open' | 'soon' | 'full' | 'running' | 'finished' */
export function getStatus(t) {
  if (t.isFinished || normalize(t.status) === 'terminé') return 'finished'
  if (normalize(t.status) === 'en cours') return 'running'
  if (t.registered === null) return 'open'
  if (getPlacesLeft(t) === 0) return 'full'
  return getFillPercent(t) >= 85 ? 'soon' : 'open'
}

export function matchesStatus(tournament, filter) {
  if (!filter) return true
  const status = getStatus(tournament)
  return status === filter || (filter === 'open' && status === 'soon')
}

/** « places restantes » / « place restante » (sans le nombre). */
export function placesLeftUnit(left) {
  return left > 1 ? 'places restantes' : 'place restante'
}

export function formatPlacesLeft(left) {
  return left === 0 ? 'Complet' : `${left} ${placesLeftUnit(left)}`
}

/** « Sam. 19 déc. · 20:00 », ou « Date à venir » si le tournoi n'a pas de date de début. */
export function formatStart(t) {
  return t.startsAt ? formatDayTime(t.startsAt) : 'Date à venir'
}

/** Périodes du filtre « Date » : la valeur vide veut dire toutes les dates. */
export const DATE_PERIODS = [
  { value: '', label: 'Toutes les dates' },
  { value: 'weekend', label: 'Ce week-end' },
  { value: 'month', label: 'Ce mois-ci' },
]

/** Samedi 00:00 et lundi 00:00 du week-end en cours (ou du prochain, en semaine), dans le fuseau du navigateur. */
function weekendBounds(now) {
  const start = new Date(now.getFullYear(), now.getMonth(), now.getDate())
  const day = start.getDay() // 0 dimanche … 6 samedi
  start.setDate(start.getDate() + (day === 0 ? -1 : 6 - day))
  const end = new Date(start)
  end.setDate(end.getDate() + 2)
  return [start, end]
}

/** Le tournoi commence dans la période choisie (« weekend », « month »), dans le fuseau du navigateur. */
export function matchesDatePeriod(tournament, period, now = new Date()) {
  if (!period) return true
  const date = tournament.startsAt
  if (!date) return false
  if (period === 'month') return date.getFullYear() === now.getFullYear() && date.getMonth() === now.getMonth()
  if (period === 'weekend') {
    const [start, end] = weekendBounds(now)
    return date >= start && date < end
  }
  return true
}

export function matchesSearch(t, query) {
  const q = query.trim().toLowerCase()
  if (!q) return true
  return `${t.title} ${t.category ?? ''} ${t.location ?? ''}`.toLowerCase().includes(q)
}