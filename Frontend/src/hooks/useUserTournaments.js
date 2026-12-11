import { useAuth } from './useAuth'
import { getMyUpcomingTournaments } from '../services/tournamentService'
import { useApiResource } from './useApiResource'

/** Tournois à venir du joueur connecté : { data, loading, error, reload }. */
export function useUserTournaments() {
  const { user } = useAuth()
  // L'identité vient du jeton ; `user.id` sert seulement à recharger quand on change de compte.
  return useApiResource(getMyUpcomingTournaments, user.id)
}