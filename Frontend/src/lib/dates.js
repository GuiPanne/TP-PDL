// Dates échangées avec l'API : stockées en UTC dans des TIMESTAMP sans fuseau, renvoyées sans « Z ».

const HAS_OFFSET = /(Z|[+-]\d{2}:?\d{2})$/i

/** Date reçue de l'API (« 2027-06-10T13:00:00 » = UTC) → Date, ou null. */
export function parseApiDate(value) {
  if (!value) return null
  return new Date(HAS_OFFSET.test(value) ? value : `${value}Z`)
}

/** Valeur d'un <input type="datetime-local"> (heure locale) → ISO UTC envoyé à l'API, ou null. */
export function toUtcIso(localValue) {
  return localValue ? new Date(localValue).toISOString() : null
}

const capitalize = (text) => text.charAt(0).toUpperCase() + text.slice(1)

/** « Sam. 19 déc. » */
export function formatDay(date) {
  return capitalize(date.toLocaleDateString('fr-FR', { weekday: 'short', day: 'numeric', month: 'short' }))
}

/** « 20:00 » */
export function formatTime(date) {
  return date.toLocaleTimeString('fr-FR', { hour: '2-digit', minute: '2-digit' })
}

/** « Sam. 19 déc. · 20:00 » */
export function formatDayTime(date) {
  return `${formatDay(date)} · ${formatTime(date)}`
}
