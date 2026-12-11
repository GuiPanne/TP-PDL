import { useAuth } from './useAuth'
import { usePlayerProfile } from './usePlayerProfile'

/**
 * Historique des tournois de l'utilisateur connecté (GET /api/users/{id}/profile).
 * Chaque entrée a la forme attendue par la page « Mes tournois » :
 *   { id, tournamentId, name, category, date, playerCount, seed, finalRank, status }
 *   - tournamentId : id utilisé dans l'adresse /tournois/:id
 *   - category, date, seed : null si inconnus
 *   - finalRank    : classement final, null tant que le tournoi n'est pas terminé
 *   - status       : 'upcoming' (à venir), 'ongoing' (en cours) ou 'finished' (terminé)
 *
 * { history, isLoading, error, reload } : `error` est un message à afficher, ou null.
 */
export function useUserHistory() {
  const { user } = useAuth()
  const { data, loading, error, reload } = usePlayerProfile(user.id)

  return {
    history: data?.history ?? [],
    isLoading: loading && !data,
    error: error ? error.message : null,
    reload,
  }
}
