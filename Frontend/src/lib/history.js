// Calculs et libellés pour la page « Mes tournois ».

export const HISTORY_FILTERS = [
  { value: 'all', label: 'Tous' },
  { value: 'upcoming', label: 'À venir' },
  { value: 'finished', label: 'Terminés' },
]

export function filterHistory(history, filter) {
  return filter === 'all' ? history : history.filter((entry) => entry.status === filter)
}

/** Chiffres du haut de page, calculés sur les tournois terminés. */
export function getHistoryStats(history) {
  const finished = history.filter((entry) => entry.status === 'finished')
  // Classement final connu seulement pour le champion et le finaliste.
  const ranks = finished.map((entry) => entry.finalRank).filter((rank) => rank !== null)

  return {
    played: finished.length,
    wins: ranks.filter((rank) => rank === 1).length,
    podiums: ranks.filter((rank) => rank <= 3).length,
    bestRank: ranks.length > 0 ? Math.min(...ranks) : null,
  }
}

/** 1 → « 1er », 3 → « 3e ». */
export const formatRank = (rank) => (rank === 1 ? '1er' : `${rank}e`)

/** « 4 juil. 2026 » */
export const formatDate = (value) =>
  new Date(value).toLocaleDateString('fr-FR', { day: 'numeric', month: 'short', year: 'numeric' })