import { useContext } from 'react'
import { AuthContext } from '../context/AuthContext'

/** { user, isAuthenticated, login, logout } */
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth doit être utilisé dans un <AuthProvider>')
  return context
}
