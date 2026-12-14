import { useAuth } from './useAuth'
import { getMyCreatedTournaments } from '../services/tournamentService'
import { useApiResource } from './useApiResource'

/** Tournois créés par le compte connecté : { data, loading, error, reload }. */
export function useCreatedTournaments() {
  const { user } = useAuth()
  // L'identité vient du jeton ; `user.id` sert seulement à recharger quand on change de compte.
  return useApiResource(getMyCreatedTournaments, user.id)
}
