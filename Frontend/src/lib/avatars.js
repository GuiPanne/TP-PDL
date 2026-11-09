// Avatars proposés à l'utilisateur, aux couleurs de la charte.
// `bg` et `fg` sont des couleurs du thème (voir index.css) ; `glyph` désigne le dessin (voir Avatar.jsx).

export const AVATAR_PRESETS = [
  { id: 'eclair', label: 'Éclair rouge', bg: 'rouge', fg: 'white', glyph: 'bolt' },
  { id: 'losange', label: 'Losange or', bg: 'encre', fg: 'or', glyph: 'diamond' },
  { id: 'anneau', label: 'Anneau encre', bg: 'or', fg: 'encre', glyph: 'ring' },
  { id: 'etincelle', label: 'Étincelle sarcelle', bg: 'sarcelle', fg: 'white', glyph: 'spark' },
  { id: 'chevrons', label: 'Chevrons', bg: 'sable', fg: 'rouge', glyph: 'chevrons' },
  { id: 'croix', label: 'Croix bordeaux', bg: 'rose-pale', fg: 'bordeaux', glyph: 'cross' },
  { id: 'barres', label: 'Barres', bg: 'bordeaux', fg: 'rose-pale', glyph: 'bars' },
  { id: 'point', label: 'Point rouge', bg: 'rouge-clair', fg: 'encre', glyph: 'dot' },
]

export const getPreset = (id) => AVATAR_PRESETS.find((p) => p.id === id)

/** Couleur du thème en valeur CSS (« white » reste du blanc pur). */
export const themeColor = (name) => (name === 'white' ? '#fff' : `var(--color-${name})`)

/**
 * Forme d'un avatar enregistré :
 *   null                              → initiales
 *   { type: 'preset', id: 'eclair' }  → avatar proposé
 *   { type: 'image', src: 'data:…' }  → image envoyée par l'utilisateur
 */
export const presetAvatar = (id) => ({ type: 'preset', id })
export const imageAvatar = (src) => ({ type: 'image', src })

/** « AB » à partir du prénom et du nom, sinon du pseudo. */
export function getInitials({ firstName, lastName, pseudo }) {
  const fromName = `${firstName?.trim()?.[0] ?? ''}${lastName?.trim()?.[0] ?? ''}`
  return (fromName || pseudo?.trim().slice(0, 2) || '?').toUpperCase()
}