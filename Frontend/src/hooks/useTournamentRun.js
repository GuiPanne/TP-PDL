import { useCallback, useEffect, useMemo, useState } from 'react'
import { getTournamentRun, setMatchWinner, startTournament } from '../api/tournamentRunApi'
import { buildRunView } from '../lib/run'

/**
 * Déroulé d'un tournoi côté API : récupère les matchs, lance le tournoi et enregistre les vainqueurs.
 * `tournamentId` est l'identifiant côté API (undefined : tournoi pas encore relié à l'API).
 * `loadState` : 'loading' | 'ready' | 'error'. `error` est le message à afficher si le chargement échoue.
 */
export function useTournamentRun(tournamentId) {
  const [data, setData] = useState(null)
  const [loadState, setLoadState] = useState('loading')
  const [error, setError] = useState(null)
  const [pending, setPending] = useState(false)
  const [actionError, setActionError] = useState(null)

  useEffect(() => {
    if (tournamentId === undefined) return undefined

    const controller = new AbortController()
    setLoadState('loading')
    getTournamentRun(tournamentId, controller.signal)
      .then((result) => {
        setData(result)
        setLoadState('ready')
      })
      .catch((e) => {
        if (e.name === 'AbortError') return
        setError(e.status === 404 ? "Le déroulé de ce tournoi n'est pas disponible." : e.message)
        setLoadState('error')
      })
    return () => controller.abort()
  }, [tournamentId])

  /** Lance une action, puis relit les matchs (le back a pu en faire avancer plusieurs). */
  const act = useCallback(
    async (action) => {
      setPending(true)
      setActionError(null)
      try {
        await action()
        setData(await getTournamentRun(tournamentId))
        return true
      } catch (e) {
        setActionError(e.message)
        return false
      } finally {
        setPending(false)
      }
    },
    [tournamentId],
  )

  const view = useMemo(() => (data ? buildRunView(data) : null), [data])

  return {
    view,
    status: data?.status ?? null,
    loadState: tournamentId === undefined ? 'error' : loadState,
    error: tournamentId === undefined ? "Ce tournoi n'est pas encore relié à l'API." : error,
    pending,
    actionError,
    clearActionError: () => setActionError(null),
    start: () => act(() => startTournament(tournamentId)),
    setWinner: (matchId, winnerUserId) => act(() => setMatchWinner(matchId, winnerUserId)),
  }
}
