import { getPlayerProfile } from '../services/userService'
import { useApiResource } from './useApiResource'

/** Profil et historique d'un joueur : { data, loading, error, reload }. */
export function usePlayerProfile(playerId) {
  return useApiResource((signal) => getPlayerProfile(playerId, signal), playerId)
}
