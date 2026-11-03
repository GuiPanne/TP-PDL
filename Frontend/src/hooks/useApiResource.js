import { useCallback, useEffect, useState } from 'react'

/**
 * Charge une ressource au montage (et quand `key` change) en appelant `fetcher(signal)`.
 * Renvoie { data, loading, error, reload } : `error` est l'ApiError, `reload` relit sans effacer les données.
 * `fetcher` n'est relu que quand `key` change : mets dans `key` tout ce dont il dépend.
 */
export function useApiResource(fetcher, key) {
  const [state, setState] = useState({ data: null, loading: true, error: null })
  const [version, setVersion] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    setState((previous) => ({ ...previous, loading: true, error: null }))

    fetcher(controller.signal)
      .then((data) => setState({ data, loading: false, error: null }))
      .catch((error) => {
        if (error.name !== 'AbortError') setState({ data: null, loading: false, error })
      })

    return () => controller.abort()
  }, [key, version])

  const reload = useCallback(() => setVersion((v) => v + 1), [])

  return { ...state, reload }
}
