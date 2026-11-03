import { useState } from 'react'

/**
 * Inscription factice : on garde juste un booléen en mémoire.
 * Plus tard, c'est ici qu'on appellera l'API.
 */
export function useRegistration() {
  const [isRegistered, setIsRegistered] = useState(false)
  return {
    isRegistered,
    register: () => setIsRegistered(true),
    unregister: () => setIsRegistered(false),
  }
}