import { getTournaments } from '../services/tournamentService'
import { useApiResource } from './useApiResource'

/** Tous les tournois publics, quel que soit leur statut : { data, loading, error }. */
export function useTournaments() {
  return useApiResource(getTournaments, 'all')
}
