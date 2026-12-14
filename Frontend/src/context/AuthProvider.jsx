import { useCallback, useEffect, useMemo, useState } from 'react'
import * as authService from '../services/authService'
import { setAuthToken, setUnauthorizedHandler } from '../services/http'
import { AuthContext } from './AuthContext'

const STORAGE_KEY = 'latournante.session'
// Ancienne session factice (avant la vraie connexion) : on l'efface pour ne pas afficher un faux administrateur.
const LEGACY_STORAGE_KEY = 'latournante.user'
// Profil modifiable (un par compte). Plus tard : ces champs viendront de l'API (PATCH /api/users/me).
const PROFILE_KEY_PREFIX = 'latournante.profile.'
const EMPTY_PROFILE = { firstName: '', lastName: '', bio: '', avatar: null }

/** Session enregistrée dans le navigateur, si elle n'a pas expiré. */
function readStoredSession() {
  try {
    localStorage.removeItem(LEGACY_STORAGE_KEY)
    const session = JSON.parse(localStorage.getItem(STORAGE_KEY))
    if (!session?.token || new Date(session.expiresAt) <= new Date()) return null
    return session
  } catch {
    return null
  }
}

function storeSession(session) {
  try {
    if (session) localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
    else localStorage.removeItem(STORAGE_KEY)
  } catch {
    // Stockage indisponible : la session reste simplement en mémoire.
  }
}

function readProfile(pseudo) {
  if (!pseudo) return EMPTY_PROFILE
  try {
    return { ...EMPTY_PROFILE, ...JSON.parse(localStorage.getItem(PROFILE_KEY_PREFIX + pseudo)) }
  } catch {
    return EMPTY_PROFILE
  }
}

function storeProfile(pseudo, profile) {
  try {
    localStorage.setItem(PROFILE_KEY_PREFIX + pseudo, JSON.stringify(profile))
  } catch {
    // Stockage indisponible : le profil reste simplement en mémoire.
  }
}

/**
 * Session de l'utilisateur connecté : jeton de l'API, et l'utilisateur qu'il représente.
 * Le jeton est transmis au client HTTP, qui l'ajoute à chaque appel.
 */
export default function AuthProvider({ children }) {
  const [session, setSession] = useState(() => {
    const stored = readStoredSession()
    setAuthToken(stored?.token ?? null)
    return stored
  })

  const applySession = useCallback((next) => {
    setAuthToken(next?.token ?? null)
    storeSession(next)
    setSession(next)
  }, [])

  // L'API refuse le jeton (expiré, compte supprimé) : on se déconnecte.
  useEffect(() => {
    setUnauthorizedHandler(() => applySession(null))
    return () => setUnauthorizedHandler(null)
  }, [applySession])

  // Au chargement, on relit l'utilisateur : ses droits ont pu changer depuis la dernière visite.
  const storedToken = session?.token
  useEffect(() => {
    if (!storedToken) return undefined
    const controller = new AbortController()
    authService
      .getMe(controller.signal)
      .then((user) => setSession((current) => {
        if (current?.token !== storedToken) return current
        const next = { ...current, user }
        storeSession(next)
        return next
      }))
      .catch(() => {
        // 401 : déjà déconnecté par le client HTTP. Serveur injoignable : on garde la session.
      })
    return () => controller.abort()
    // Seulement au premier rendu : les sessions ouvertes ensuite viennent de l'API et sont à jour.
  }, [])

  // Profil du compte connecté : on recharge celui du bon compte quand on se connecte ou se déconnecte.
  const pseudo = session?.user?.pseudo ?? null
  const [profileOwner, setProfileOwner] = useState(pseudo)
  const [profile, setProfile] = useState(() => readProfile(pseudo))
  if (profileOwner !== pseudo) {
    setProfileOwner(pseudo)
    setProfile(readProfile(pseudo))
  }

  const value = useMemo(
    () => ({
      user: session?.user ? { ...session.user, ...profile } : null,
      isAuthenticated: session !== null,
      isAdmin: Boolean(session?.user?.isAdmin),
      /** Lève une ApiError si les identifiants sont refusés. */
      login: async (credentials) => applySession(await authService.login(credentials)),
      /** Crée le compte et connecte directement. Lève une ApiError (400, 409). */
      register: async (account) => applySession(await authService.register(account)),
      logout: () => applySession(null),
      /** Modifie le profil (prénom, nom, bio, photo) : jamais le pseudo ni l'e-mail. Plus tard : PATCH /api/users/me. */
      updateProfile: (changes) => {
        const next = {
          firstName: changes.firstName ?? '',
          lastName: changes.lastName ?? '',
          bio: changes.bio ?? '',
          avatar: changes.avatar ?? null,
        }
        storeProfile(pseudo, next)
        setProfile(next)
      },
    }),
    [session, profile, pseudo, applySession],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}