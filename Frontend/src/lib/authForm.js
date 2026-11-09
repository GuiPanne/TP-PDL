// Règles des formulaires de connexion et d'inscription, alignées sur la table Utilisateur :
// email VARCHAR(50), pseudo VARCHAR(50), hash_password (le mot de passe n'est jamais stocké en clair, côté API).

export const PSEUDO_MIN = 3
export const PSEUDO_MAX = 50
export const EMAIL_MAX = 50
export const PASSWORD_MIN = 8
export const PASSWORD_MAX = 72 // limite de bcrypt

export const INITIAL_LOGIN = { pseudo: '', password: '' }
export const INITIAL_REGISTER = { pseudo: '', email: '', password: '', confirmation: '' }

const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/
const PSEUDO_PATTERN = /^[\p{L}\p{N}_.-]+$/u

function validateEmail(email) {
  const value = email.trim()
  if (!value) return 'Indique ton e-mail.'
  if (!EMAIL_PATTERN.test(value)) return "Cet e-mail n'a pas l'air valide."
  return null
}

/**
 * Renvoie { champ: message } pour chaque champ invalide (objet vide = formulaire valide).
 * La connexion se fait par pseudo : on vérifie seulement que les champs sont remplis.
 */
export function validateLogin(values) {
  const errors = {}

  if (!values.pseudo.trim()) errors.pseudo = 'Indique ton pseudo.'
  if (!values.password) errors.password = 'Indique ton mot de passe.'

  return errors
}

/** Même principe que validateLogin, avec le pseudo et la confirmation du mot de passe. */
export function validateRegister(values) {
  const errors = {}
  const pseudo = values.pseudo.trim()

  if (!pseudo) errors.pseudo = 'Choisis un pseudo.'
  else if (pseudo.length < PSEUDO_MIN) errors.pseudo = `Au moins ${PSEUDO_MIN} caractères.`
  else if (!PSEUDO_PATTERN.test(pseudo)) errors.pseudo = 'Lettres, chiffres, « _ », « - » et « . » seulement.'

  const emailError = validateEmail(values.email)
  if (emailError) errors.email = emailError

  if (!values.password) errors.password = 'Choisis un mot de passe.'
  else if (values.password.length < PASSWORD_MIN) errors.password = `Au moins ${PASSWORD_MIN} caractères.`

  if (!values.confirmation) errors.confirmation = 'Retape ton mot de passe.'
  else if (values.confirmation !== values.password) errors.confirmation = 'Les deux mots de passe sont différents.'

  return errors
}
