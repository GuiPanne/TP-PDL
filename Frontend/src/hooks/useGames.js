import { getGames } from '../services/gameService'
import { useApiResource } from './useApiResource'

/** Liste des jeux proposés à la création d'un tournoi : { data, loading, error, reload }. */
export function useGames() {
  return useApiResource(getGames, 'all')
}
