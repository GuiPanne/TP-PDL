// Appels HTTP vers le backend. Par défaut les URLs sont relatives (/api/...) :
// en dev c'est le proxy de Vite qui les relaie, sinon on peut fixer VITE_API_URL.
const BASE_URL = import.meta.env.VITE_API_URL ?? ''

export class ApiError extends Error {
  constructor(status, message) {
    super(message)
    this.status = status
  }
}

async function readErrorMessage(response) {
  const fallback = response.status >= 500 ? 'Le serveur est indisponible ou a rencontré une erreur.' : `Erreur ${response.status}`
  try {
    const problem = await response.json()
    return problem.detail ?? problem.title ?? fallback
  } catch {
    return fallback
  }
}

/** Appelle l'API et renvoie le JSON (ou null pour une réponse vide). Lève une ApiError en cas d'échec. */
export async function request(path, { method = 'GET', body, signal } = {}) {
  let response
  try {
    response = await fetch(`${BASE_URL}${path}`, {
      method,
      signal,
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new ApiError(0, 'Impossible de joindre le serveur.')
  }

  if (!response.ok) throw new ApiError(response.status, await readErrorMessage(response))
  return response.status === 204 ? null : response.json()
}
