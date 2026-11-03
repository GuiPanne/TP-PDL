import { getOpenTournaments } from '../services/tournamentService'
import { useApiResource } from './useApiResource'

/** Tournois ouverts aux inscriptions : { data, loading, error }. */
export function useOpenTournaments() {
  return useApiResource(getOpenTournaments, 'open')
}
