import { useCallback, useEffect, useMemo, useState } from 'react'
import { buildRunView } from '../lib/run'
import { isStarted } from '../lib/tournaments'
import { getTournamentRun, setMatchWinner } from '../services/matchService'
import { generateBracket, startTournament } from '../services/tournamentService'

/**
 * Déroulé d'un tournoi côté API : lance le tournoi, récupère ses matchs et enregistre les vainqueurs.
 * Les matchs ne sont lus qu'une fois le tournoi lancé. `onTournamentChanged` (facultatif) est appelé
 * après une action pour que la page relise le tournoi (son statut change au lancement).
 * `loadState` : 'idle' (pas lancé) | 'loading' | 'ready' | 'error'. `error` : message si le chargement échoue.
 */
export function useTournamentRun(tournament, onTournamentChanged) {
  const tournamentId = tournament?.id
  const started = tournament ? isStarted(tournament) : false

  const [data, setData] = useState(null)
  const [loadState, setLoadState] = useState('idle')
  const [error, setError] = useState(null)
  const [pending, setPending] = useState(false)
  const [actionError, setActionError] = useState(null)

  const fetchRun = useCallback(
    async (signal) => {
      try {
        setData(await getTournamentRun(tournamentId, signal))
        setLoadState('ready')
      } catch (e) {
        if (e.name === 'AbortError') return
        setError(e.status === 404 ? "Le déroulé de ce tournoi n'est pas disponible." : e.message)
        setLoadState('error')
      }
    },
    [tournamentId],
  )

  useEffect(() => {
    if (tournamentId === undefined || !started) return undefined

    const controller = new AbortController()
    setLoadState('loading')
    fetchRun(controller.signal)
    return () => controller.abort()
  }, [tournamentId, started, fetchRun])

  /** Lance une action ; en cas de succès, relit le tournoi puis les matchs (le back a pu en faire avancer plusieurs). */
  const act = useCallback(
    async (action) => {
      setPending(true)
      setActionError(null)
      try {
        await action()
      } catch (e) {
        setActionError(e.message)
        setPending(false)
        return false
      }
      await onTournamentChanged?.()
      await fetchRun()
      setPending(false)
      return true
    },
    [onTournamentChanged, fetchRun],
  )

  const view = useMemo(() => (data ? buildRunView(data) : null), [data])

  return {
    view,
    loadState,
    error,
    pending,
    actionError,
    clearActionError: () => setActionError(null),
    start: () => act(() => startTournament(tournamentId)),
    generateBracket: () => act(() => generateBracket(tournamentId)),
    setWinner: (matchId, winnerUserId) => act(() => setMatchWinner(matchId, winnerUserId)),
  }
}
