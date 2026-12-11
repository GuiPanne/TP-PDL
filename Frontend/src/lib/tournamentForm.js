// Règles du formulaire de création, alignées sur la base :
// - Tournoi : nom VARCHAR(50), description VARCHAR(100), date_deb, date_fin, nb_joueurs, a_poule, a_loser_bracket,
//   Id_Jeu (un jeu de la table Jeu, choisi dans une liste),
//   et Id_Statut (obligatoire, mais pas saisi : un nouveau tournoi démarre « Inscriptions ouvertes ») ;
// - Poule : nb_joueur_qualifie (un nombre de poules et de qualifiés par poule si a_poule) ;
// - Arbre : type, déduit de l'option loser bracket ;
// - est_public : un tournoi privé n'apparaît pas dans la liste, seuls son organisateur et les administrateurs le voient.

export const NAME_MAX = 50
export const DESCRIPTION_MAX = 100
export const MIN_PLAYERS = 2
export const MAX_PLAYERS = 512
export const PLAYER_PRESETS = [8, 16, 32, 64, 128]

// Libellé du statut (table Statut) donné à tout nouveau tournoi.
export const NEW_TOURNAMENT_STATUS = 'Inscriptions ouvertes'

export const INITIAL_VALUES = {
  name: '',
  description: '',
  gameId: '',
  startsAt: '',
  endsAt: '',
  playerCount: '16',
  hasGroups: false,
  groupCount: '4',
  qualifiedPerGroup: '2',
  hasLosersBracket: false,
  isPublic: true,
}

/** Renvoie { champ: message } pour chaque champ invalide (objet vide = formulaire valide). */
export function validate(values) {
  const errors = {}
  const name = values.name.trim()
  const playerCount = Number(values.playerCount)

  if (!name) errors.name = 'Donne un nom au tournoi.'

  if (!values.gameId) errors.gameId = 'Choisis le jeu du tournoi.'

  if (!values.startsAt) errors.startsAt = 'Choisis la date de début.'
  else if (new Date(values.startsAt) <= new Date()) errors.startsAt = 'La date de début doit être dans le futur.'

  if (values.endsAt && values.startsAt && values.endsAt <= values.startsAt) {
    errors.endsAt = 'La fin doit être après le début.'
  }

  if (!Number.isInteger(playerCount) || playerCount < MIN_PLAYERS || playerCount > MAX_PLAYERS) {
    errors.playerCount = `Entre ${MIN_PLAYERS} et ${MAX_PLAYERS} joueurs.`
  }

  if (values.hasGroups && !errors.playerCount) {
    const groupCount = Number(values.groupCount)
    const maxGroups = Math.floor(playerCount / 2)
    if (!Number.isInteger(groupCount) || groupCount < 1 || groupCount > maxGroups) {
      errors.groupCount = `Entre 1 et ${maxGroups} poules.`
    } else {
      const perGroup = Math.floor(playerCount / groupCount)
      const qualified = Number(values.qualifiedPerGroup)
      if (!Number.isInteger(qualified) || qualified < 1 || qualified >= perGroup) {
        errors.qualifiedPerGroup = `Entre 1 et ${perGroup - 1} qualifiés par poule.`
      } else if (groupCount * qualified < 2) {
        errors.qualifiedPerGroup = 'Il faut au moins 2 qualifiés au total pour former un arbre.'
      }
    }
  }

  return errors
}

/** Joueurs par poule (arrondi à l'inférieur), ou null si le nombre de poules n'est pas exploitable. */
export function getPlayersPerGroup(values) {
  const players = Number(values.playerCount)
  const groups = Number(values.groupCount)
  if (!Number.isInteger(players) || !Number.isInteger(groups) || groups < 1 || players < groups) return null
  return Math.floor(players / groups)
}

/**
 * Taille de l'arbre d'élimination : plus petite puissance de 2 pouvant accueillir tous les qualifiés.
 * Les places vides sont des « byes » : les mieux classés passent directement au tour suivant.
 * Renvoie null tant que les nombres saisis ne sont pas valides.
 */
export function getBracketInfo(values) {
  const errors = validate(values)
  if (errors.playerCount || errors.groupCount || errors.qualifiedPerGroup) return null

  const qualifiers = values.hasGroups
    ? Number(values.groupCount) * Number(values.qualifiedPerGroup)
    : Number(values.playerCount)

  let bracketSize = 2
  while (bracketSize < qualifiers) bracketSize *= 2

  return { qualifiers, bracketSize, byes: bracketSize - qualifiers }
}

/** Libellé du format déduit des deux options (poules, loser bracket). */
export function getFormatLabel({ hasGroups, hasLosersBracket }) {
  if (hasGroups && hasLosersBracket) return 'Poules, puis double élimination'
  if (hasGroups) return 'Poules, puis élimination directe'
  if (hasLosersBracket) return 'Double élimination'
  return 'Élimination directe'
}

/** Libellé de la visibilité choisie. */
export const getVisibilityLabel = (isPublic) => (isPublic ? 'Public : visible dans la liste des tournois' : 'Privé : visible seulement par toi')

/** « sam. 19 déc., 20:00 » à partir d'une valeur de <input type="datetime-local">. */
export function formatDateTime(value) {
  if (!value) return null
  return new Date(value).toLocaleString('fr-FR', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

/** Corps de la future requête POST /api/tournaments (noms de l'entité Tournament côté API). */
export function toPayload(values) {
  const bracket = getBracketInfo(values)
  return {
    name: values.name.trim(),
    description: values.description.trim() || null,
    gameId: Number(values.gameId),
    startsAt: values.startsAt,
    endsAt: values.endsAt || null,
    playerCount: Number(values.playerCount),
    hasGroups: values.hasGroups,
    groupCount: values.hasGroups ? Number(values.groupCount) : null,
    qualifiedPerGroup: values.hasGroups ? Number(values.qualifiedPerGroup) : null,
    hasLosersBracket: values.hasLosersBracket,
    isPublic: values.isPublic,
    qualifierCount: bracket.qualifiers,
    bracketSize: bracket.bracketSize,
    byeCount: bracket.byes,
    bracketTypes: values.hasLosersBracket ? ['Winner Bracket', 'Loser Bracket'] : ['Winner Bracket'],
    statusLabel: NEW_TOURNAMENT_STATUS,
    isFinished: false,
  }
}
