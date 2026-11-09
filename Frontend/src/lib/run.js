// Met en forme les matchs renvoyés par l'API pour l'affichage (voir services/matchService.js).
// Aucune règle de tournoi ici : poules, arbre et progression sont générés par le backend.

const ROUND_TITLES = ['Finale', 'Demi-finales', 'Quarts de finale', '8es de finale']
const ROUND_CODES = ['F', 'DF', 'QF', '8e']

/** Titre et code court d'un tour. `lastRound` est le dernier tour de l'étape (la finale). */
function nameRound(stage, round, lastRound, hasLosers) {
  if (stage === 'losers') {
    return round === lastRound ? { title: 'Finale des perdants', code: 'FP' } : { title: `Tour ${round}`, code: `P${round}` }
  }
  // Avec un loser bracket, le dernier tour du tableau gagnant est la grande finale.
  if (hasLosers && round === lastRound) return { title: 'Grande finale', code: 'GF' }

  const fromEnd = lastRound - round - (hasLosers ? 1 : 0)
  if (fromEnd >= ROUND_TITLES.length) return { title: `Tour ${round}`, code: `T${round}` }
  if (hasLosers && fromEnd === 0) return { title: 'Finale des gagnants', code: 'FG' }
  return { title: ROUND_TITLES[fromEnd], code: ROUND_CODES[fromEnd] }
}

const slotKey = (matchId, slot) => `${matchId}:${slot}`

/**
 * Prépare ce que la page affiche à partir de la réponse de l'API :
 * poules, colonnes de tours (tableau gagnant et loser bracket), progression, vainqueur.
 */
export function buildRunView(data) {
  const { matches } = data
  const inStage = (stage) => matches.filter((m) => m.stage === stage)
  const hasLosers = inStage('losers').length > 0
  const lastRound = {
    // La finale décisive (conditionnelle) se joue après la grande finale : elle n'en change pas les noms.
    winners: Math.max(0, ...inStage('winners').filter((m) => !m.isConditional).map((m) => m.round)),
    losers: Math.max(0, ...inStage('losers').map((m) => m.round)),
  }

  const roundName = (m) =>
    m.isConditional ? { title: 'Finale décisive', code: 'FD' } : nameRound(m.stage, m.round, lastRound[m.stage], hasLosers)
  const matchesInRound = (m) => matches.filter((o) => o.stage === m.stage && o.round === m.round).length
  const codeOf = (m) => {
    if (m.stage === 'group') return m.groupName
    const { code } = roundName(m)
    return matchesInRound(m) === 1 ? code : `${code} ${m.position}`
  }

  // D'où vient le joueur d'une place encore vide : « Vainqueur QF 2 », « Perdant DF 1 »...
  const origins = new Map()
  for (const m of matches) {
    if (m.winnerGoesTo) origins.set(slotKey(m.winnerGoesTo.matchId, m.winnerGoesTo.slot), `Vainqueur ${codeOf(m)}`)
    if (m.loserGoesTo) origins.set(slotKey(m.loserGoesTo.matchId, m.loserGoesTo.slot), `Perdant ${codeOf(m)}`)
  }

  const toView = (m) => {
    const winnerSlot = m.winnerSlot ?? null
    const slots = [1, 2].map((slot) => {
      const player = m.players.find((p) => p.slot === slot)
      return {
        slot,
        userId: player?.userId ?? null,
        pseudo: player?.pseudo ?? null,
        score: player?.score ?? null,
        isFictional: player?.isFictional ?? false,
        placeholder: player ? null : (origins.get(slotKey(m.id, slot)) ?? 'À déterminer'),
        isWinner: winnerSlot === slot,
        isLoser: Boolean(player) && winnerSlot !== null && winnerSlot !== slot,
      }
    })
    // 'waiting' : il manque un joueur · 'ready' : prêt à être joué · 'played' · 'bye' : exempté d'office.
    const state = winnerSlot !== null ? (m.players.length < 2 ? 'bye' : 'played') : m.players.length === 2 ? 'ready' : 'waiting'
    return { id: m.id, code: codeOf(m), groupName: m.groupName, round: m.round, position: m.position, state, slots }
  }

  const columnsOf = (stage) => {
    const rounds = [...new Set(inStage(stage).map((m) => m.round))].sort((a, b) => a - b)
    return rounds.map((round) => {
      const inRound = inStage(stage).filter((m) => m.round === round).sort((a, b) => a.position - b.position)
      return { round, title: roundName(inRound[0]).title, matches: inRound.map(toView) }
    })
  }

  // Les byes (qualifiés d'office) ne comptent pas comme des matchs à jouer.
  const playable = matches.filter((m) => !m.isBye && (m.winnerSlot !== null || m.players.length === 2))
  const played = playable.filter((m) => m.winnerSlot !== null)

  const groups = (data.groups ?? []).map((group) => ({
    ...group,
    matches: matches.filter((m) => m.groupName === group.name).map(toView),
  }))

  return {
    isEmpty: matches.length === 0,
    finished: Boolean(data.isFinished),
    champion: data.champion ?? null,
    progress: { played: played.length, total: playable.length },
    groups,
    // Tous les matchs de poule sont joués : l'administrateur peut demander la génération du tableau.
    groupStageDone: groups.length > 0 && groups.every((g) => g.matches.every((m) => m.state === 'played')),
    winners: columnsOf('winners'),
    losers: columnsOf('losers'),
    matchesById: new Map(matches.map((m) => [m.id, toView(m)])),
  }
}
