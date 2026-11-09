import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'

/**
 * Réserve les pages enfants aux utilisateurs connectés (sinon : page de connexion).
 * `adminOnly` les réserve aux administrateurs (sinon : accueil).
 */
export default function RequireAuth({ adminOnly = false }) {
  const { isAuthenticated, isAdmin } = useAuth()
  if (!isAuthenticated) return <Navigate to="/connexion" replace />
  if (adminOnly && !isAdmin) return <Navigate to="/" replace />
  return <Outlet />
}
