import { cx } from '../../lib/cx'
import { getBracketInfo } from '../../lib/tournamentForm'
import Icon from '../ui/Icon'

const plural = (n, one, many) => (n > 1 ? many : one)

/** Annonce en direct la taille de l'arbre et les « byes » qu'elle entraîne. */
export default function BracketNotice({ values }) {
  const bracket = getBracketInfo(values)
  if (!bracket) return null

  const { qualifiers, bracketSize, byes } = bracket
  const hasByes = byes > 0

  return (
    <div
      role="status"
      className={cx(
        'cut-m flex items-start gap-3.5 px-5 py-4 text-[15px] leading-normal font-semibold',
        hasByes ? 'bg-or text-encre' : 'bg-sarcelle-pale text-sarcelle-fonce',
      )}
    >
      <Icon name={hasByes ? 'format' : 'check'} size={22} className="mt-0.5 flex-none" />
      <p>
        <strong className="font-extrabold">
          {qualifiers} {plural(qualifiers, 'qualifié', 'qualifiés')} pour l'arbre d'élimination
          {hasByes ? ` : l'arbre sera complété à ${bracketSize} places.` : ' : arbre complet, aucun bye.'}
        </strong>{' '}
        {hasByes && (
          <>
            Les {byes} {plural(byes, 'mieux classé', 'mieux classés')} {plural(byes, 'passe', 'passent')} directement au
            tour suivant (bye), sans jouer le premier tour.
            {values.hasLosersBracket && ' Le loser bracket en tient compte : il y a moins de perdants au premier tour.'}
          </>
        )}
      </p>
    </div>
  )
}
