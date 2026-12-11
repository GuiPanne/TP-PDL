import { getUserHistory } from '../services/tournamentService'
import { useApiResource } from './useApiResource'
import { useAuth } from './useAuth'

/**
 * Tournois du compte connecté (table PARTICIPER + infos du tournoi), au format de la page « Mes tournois »
 * (voir toHistoryEntry dans services/mappers.js).
 * { history, isLoading, error, reload } : `error` est le message à afficher, null sinon.
 */
export function useUserHistory() {
  const { user } = useAuth()
  const userId = user?.id ?? null
  const { data, loading, error, reload } = useApiResource(
    (signal) => (userId === null ? Promise.resolve([]) : getUserHistory(userId, signal)),
    userId,
  )

  return {
    history: data ?? [],
    isLoading: loading && !data,
    error: error ? "Impossible de charger ton historique." : null,
    reload,
  }
}
