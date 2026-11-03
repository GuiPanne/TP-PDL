import { useMemo, useState } from 'react'
import { AuthContext } from './AuthContext'

const STORAGE_KEY = 'latournante.user'

// Compte factice : tant que l'API d'authentification n'existe pas,
// « Connexion » identifie directement l'administrateur.
const FAKE_ADMIN = { pseudo: 'Admin', email: 'admin@latournante.fr', isAdmin: true }

function readStoredUser() {
  try {
    return JSON.parse(localStorage.getItem(STORAGE_KEY))
  } catch {
    return null
  }
}

function storeUser(user) {
  try {
    if (user) localStorage.setItem(STORAGE_KEY, JSON.stringify(user))
    else localStorage.removeItem(STORAGE_KEY)
  } catch {
    // Stockage indisponible : la session reste simplement en mémoire.
  }
}

/** Garde l'utilisateur connecté en mémoire (et dans le navigateur pour survivre à un rechargement). */
export default function AuthProvider({ children }) {
  const [user, setUser] = useState(readStoredUser)

  const value = useMemo(
    () => ({
      user,
      isAuthenticated: user !== null,
      login: () => {
        setUser(FAKE_ADMIN)
        storeUser(FAKE_ADMIN)
      },
      logout: () => {
        setUser(null)
        storeUser(null)
      },
    }),
    [user],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
