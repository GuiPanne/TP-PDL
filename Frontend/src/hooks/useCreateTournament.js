import { useState } from 'react'
import { createTournament } from '../services/tournamentService'

/**
 * Création d'un tournoi via l'API.
 * `created` : le tournoi créé (null avant). `error` : l'ApiError du dernier essai (null si tout va bien).
 * `create(payload)` renvoie true en cas de succès.
 */
export function useCreateTournament() {
  const [created, setCreated] = useState(null)
  const [pending, setPending] = useState(false)
  const [error, setError] = useState(null)

  const create = async (payload) => {
    setPending(true)
    setError(null)
    try {
      setCreated(await createTournament(payload))
      return true
    } catch (e) {
      setError(e)
      return false
    } finally {
      setPending(false)
    }
  }

  return {
    created,
    pending,
    error,
    create,
    reset: () => {
      setCreated(null)
      setError(null)
    },
  }
}
