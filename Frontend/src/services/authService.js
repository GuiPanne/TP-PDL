// Appels d'authentification (voir Backend/Auth.md) :
//   POST /api/auth/register  { pseudo, email, password }  → 201 { accessToken, expiresAt, user } ; 400 ; 409
//   POST /api/auth/login     { pseudo, password }         → 200 { accessToken, expiresAt, user } ; 400 ; 401
//   GET  /api/auth/me        (jeton)                      → 200 user ; 401

import { request } from './http'
import { toSession, toUser } from './mappers'

export async function login({ pseudo, password }) {
  return toSession(await request('/api/auth/login', { method: 'POST', body: { pseudo, password } }))
}

export async function register({ pseudo, email, password }) {
  return toSession(await request('/api/auth/register', { method: 'POST', body: { pseudo, email, password } }))
}

export async function getMe(signal) {
  return toUser(await request('/api/auth/me', { signal }))
}
