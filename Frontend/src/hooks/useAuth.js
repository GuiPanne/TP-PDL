import { useContext } from 'react'
import { AuthContext } from '../context/AuthContext'

/**
 * { user, isAuthenticated, isAdmin, login, register, logout, updateProfile }
 * login et register lèvent une ApiError en cas de refus.
 * `user` contient aussi le profil : firstName, lastName, bio, avatar.
 */
export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth doit être utilisé dans un <AuthProvider>')
  return context
}