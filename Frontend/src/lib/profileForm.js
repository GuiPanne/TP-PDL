// Règles des formulaires du profil.
// Le pseudo et l'e-mail ne sont pas modifiables : ils sont affichés mais jamais envoyés.
// Colonnes à ajouter à la table Utilisateur : prenom, nom, bio, photo.

import { PASSWORD_MAX, PASSWORD_MIN } from './authForm'

export const FIRST_NAME_MAX = 50
export const LAST_NAME_MAX = 50
export const BIO_MAX = 300

export const INITIAL_PASSWORD = { current: '', next: '', confirmation: '' }

const NAME_PATTERN = /^[\p{L}][\p{L}' -]*$/u

/** Valeurs de départ du formulaire d'informations, à partir de l'utilisateur connecté. */
export const toProfileValues = (user) => ({
  firstName: user.firstName ?? '',
  lastName: user.lastName ?? '',
  bio: user.bio ?? '',
  avatar: user.avatar ?? null,
})

const normalize = (v) => ({
  firstName: v.firstName.trim(),
  lastName: v.lastName.trim(),
  bio: v.bio.trim(),
  avatar: v.avatar,
})

/** Le formulaire a-t-il changé par rapport à l'utilisateur enregistré ? (les espaces autour sont ignorés) */
export const isProfileDirty = (values, user) =>
  JSON.stringify(normalize(values)) !== JSON.stringify(normalize(toProfileValues(user)))

/** Prénom, nom et bio sont facultatifs : on vérifie seulement ce qui est rempli. */
export function validateProfile(values) {
  const errors = {}
  const firstName = values.firstName.trim()
  const lastName = values.lastName.trim()

  if (firstName && !NAME_PATTERN.test(firstName)) errors.firstName = 'Lettres, espaces, « - » et « \' » seulement.'
  if (lastName && !NAME_PATTERN.test(lastName)) errors.lastName = 'Lettres, espaces, « - » et « \' » seulement.'
  if (values.bio.trim().length > BIO_MAX) errors.bio = `${BIO_MAX} caractères maximum.`

  return errors
}

export function validatePassword(values) {
  const errors = {}

  if (!values.current) errors.current = 'Indique ton mot de passe actuel.'

  if (!values.next) errors.next = 'Choisis un nouveau mot de passe.'
  else if (values.next.length < PASSWORD_MIN) errors.next = `Au moins ${PASSWORD_MIN} caractères.`
  else if (values.next.length > PASSWORD_MAX) errors.next = `${PASSWORD_MAX} caractères maximum.`
  else if (values.next === values.current) errors.next = "Le nouveau mot de passe doit être différent de l'ancien."

  if (!values.confirmation) errors.confirmation = 'Retape le nouveau mot de passe.'
  else if (values.confirmation !== values.next) errors.confirmation = 'Les deux mots de passe sont différents.'

  return errors
}

/** Corps de la future requête PATCH /api/users/me (sans pseudo ni e-mail). */
export function toProfilePayload(values) {
  return {
    firstName: values.firstName.trim() || null,
    lastName: values.lastName.trim() || null,
    bio: values.bio.trim() || null,
    avatar: values.avatar,
  }
}