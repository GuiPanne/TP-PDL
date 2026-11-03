import { useState } from 'react'

/**
 * Création factice : on garde juste le tournoi créé en mémoire.
 * Plus tard, c'est ici qu'on appellera l'API (POST /api/tournaments).
 */
export function useCreateTournament() {
  const [created, setCreated] = useState(null)
  return {
    created,
    create: (payload) => setCreated(payload),
    reset: () => setCreated(null),
  }
}
