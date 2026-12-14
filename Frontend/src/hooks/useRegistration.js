import { useState } from 'react'
import { joinTournament, leaveTournament } from '../services/tournamentService'

/**
 * Inscription du compte connecté à un tournoi, enregistrée par l'API.
 * `onChanged` est appelé après chaque inscription ou désinscription réussie (la page relit le tournoi et les inscrits).
 * { register, unregister, pending, error } : `error` est le message à afficher, null sinon.
 */
export function useRegistration(tournamentId, onChanged) {
  const [pending, setPending] = useState(false)
  const [error, setError] = useState(null)

  const run = async (action) => {
    setPending(true)
    setError(null)
    try {
      await action(tournamentId)
      onChanged?.()
    } catch (e) {
      setError(e.message)
    } finally {
      setPending(false)
    }
  }

  return {
    register: () => run(joinTournament),
    unregister: () => run(leaveTournament),
    pending,
    error,
  }
}
