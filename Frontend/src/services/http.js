// Appels HTTP vers le backend. Par défaut les URLs sont relatives (/api/...) :
// en dev c'est le proxy de Vite qui les relaie, sinon on peut fixer VITE_API_URL.
const BASE_URL = import.meta.env.VITE_API_URL ?? ''

// Jeton de connexion ajouté à chaque appel (voir AuthProvider), et réaction quand il n'est plus accepté.
let authToken = null
let onUnauthorized = null

export function setAuthToken(token) {
  authToken = token
}

/** `handler` est appelé quand l'API refuse le jeton envoyé (expiré, ou compte supprimé). */
export function setUnauthorizedHandler(handler) {
  onUnauthorized = handler
}

// Messages par défaut quand l'API ne renvoie pas de corps (les refus d'authentification, par exemple).
const DEFAULT_MESSAGES = {
  401: 'Connecte-toi pour continuer.',
  403: "Cette action est réservée à l'organisateur du tournoi.",
}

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
  const fallback =
    response.status >= 500
      ? 'Le serveur est indisponible ou a rencontré une erreur.'
      : (DEFAULT_MESSAGES[response.status] ?? `Erreur ${response.status}`)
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
  const sentToken = authToken
  const headers = {}
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (sentToken) headers.Authorization = `Bearer ${sentToken}`

  let response
  try {
    response = await fetch(`${BASE_URL}${path}`, {
      method,
      signal,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch (error) {
    if (error.name === 'AbortError') throw error
    throw new ApiError(0, 'Impossible de joindre le serveur.')
  }

  // Jeton refusé : la session n'est plus valable, on déconnecte.
  if (response.status === 401 && sentToken) {
    onUnauthorized?.()
    throw new ApiError(401, 'Ta session a expiré : reconnecte-toi.')
  }
  if (!response.ok) throw await readError(response)
  return response.status === 204 ? null : response.json()
}
