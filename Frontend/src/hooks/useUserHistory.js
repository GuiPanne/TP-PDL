import { useCallback, useEffect, useState } from 'react'

/**
 * Récupère l'historique des tournois de l'utilisateur connecté (table PARTICIPER + infos du tournoi).
 * Chaque entrée a la forme attendue par la page « Mes tournois » :
 *   { id, tournamentId, name, category, date, playerCount, seed, finalRank, status }
 *   - tournamentId : id utilisé dans l'adresse /tournois/:id (null → pas de lien)
 *   - date         : date ISO du tournoi
 *   - finalRank    : classement final, null tant que le tournoi n'est pas terminé
 *   - status       : 'upcoming' (à venir) ou 'finished' (terminé)
 */
async function fetchUserHistory() {
  // Pas encore d'API : l'historique est vide.
  // Plus tard : GET /api/users/me/tournaments, puis adapter chaque ligne à la forme ci-dessus.
  return []
}

/** { history, isLoading, error, reload } */
export function useUserHistory() {
  const [state, setState] = useState({ history: [], isLoading: true, error: null })
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    let cancelled = false

    fetchUserHistory()
      .then((history) => {
        if (!cancelled) setState({ history, isLoading: false, error: null })
      })
      .catch(() => {
        if (!cancelled) setState({ history: [], isLoading: false, error: "Impossible de charger ton historique." })
      })

    return () => {
      cancelled = true
    }
  }, [attempt])

  /** Relance le chargement (bouton « Réessayer »). */
  const reload = useCallback(() => {
    setState((prev) => ({ ...prev, isLoading: true, error: null }))
    setAttempt((n) => n + 1)
  }, [])

  return { ...state, reload }
}