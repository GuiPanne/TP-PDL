import { getTournamentPlayers } from '../services/tournamentService'
import { useApiResource } from './useApiResource'

/** Joueurs inscrits à un tournoi : { data: [{ userId, pseudo, seed }], loading, error }. */
export function useTournamentPlayers(id) {
  return useApiResource((signal) => getTournamentPlayers(id, signal), id)
}
