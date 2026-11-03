import { getTournament } from '../services/tournamentService'
import { useApiResource } from './useApiResource'

/** Un tournoi par son id : { data, loading, error, reload }. `error.status === 404` : tournoi introuvable. */
export function useTournament(id) {
  return useApiResource((signal) => getTournament(id, signal), id)
}
