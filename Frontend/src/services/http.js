// Appels HTTP vers le backend. Par défaut les URLs sont relatives (/api/...) :
// en dev c'est le proxy de Vite qui les relaie, sinon on peut fixer VITE_API_URL.
const BASE_URL = import.meta.env.VITE_API_URL ?? ''

/** `status` : code HTTP (0 si le serveur est injoignable). `fieldErrors` : { champ: [messages] } d'un 400 de validation. */
export class ApiError extends Error {
  constructor(status, message, fieldErrors = {}) {
    super(message)
    this.status = status
    this.fieldErrors = fieldErrors
  }
}

/** Lit le message d'une réponse en erreur : ProblemDetails / ValidationProblemDetails d'ASP.NET, sinon un texte par défaut. */
async function readError(response) {
  const fallback = response.status >= 500 ? 'Le serveur est indisponible ou a rencontré une erreur.' : `Erreur ${response.status}`
  try {
    const problem = await response.json()
    const fieldErrors = problem.errors ?? {}
    const firstFieldError = Object.values(fieldErrors).flat()[0]
    return new ApiError(response.status, firstFieldError ?? problem.detail ?? problem.title ?? fallback, fieldErrors)
  } catch {
    return new ApiError(response.status, fallback)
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

  if (!response.ok) throw await readError(response)
  return response.status === 204 ? null : response.json()
}
