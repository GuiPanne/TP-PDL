import { Link } from 'react-router-dom'
import { useAuth } from '../../../hooks/useAuth'
import { cx } from '../../../lib/cx'
import FictionalBadge from '../../ui/FictionalBadge'
import Icon from '../../ui/Icon'

const initials = (pseudo) => pseudo.replace(/[^A-Za-z]/g, '').slice(0, 2).toUpperCase()

/** `linkable` : le pseudo d'un autre vrai joueur mène à son profil (pas dans une carte déjà cliquable en entier). */
function Slot({ slot, bordered, linkable = false }) {
  const { user } = useAuth()
  const empty = slot.pseudo === null
  const hasProfile = linkable && !empty && slot.userId !== null && !slot.isFictional && slot.userId !== user?.id

  return (
    <div
      className={cx(
        'flex items-center gap-2.5 px-3 py-[11px]',
        bordered && 'border-b-2 border-sable',
        slot.isWinner && 'bg-sarcelle-pale',
      )}
    >
      <span
        className={cx(
          'disp inline-flex size-[26px] flex-none items-center justify-center text-base font-black',
          empty ? 'bg-sable' : slot.isWinner ? 'bg-sarcelle text-white' : 'bg-encre text-white',
        )}
      >
        {empty ? '—' : initials(slot.pseudo)}
      </span>
      <span
        className={cx(
          'min-w-0 flex-1 truncate text-sm',
          empty && 'font-bold text-gris-doux italic',
          slot.isLoser && 'font-bold text-gris-doux line-through',
          !empty && !slot.isLoser && 'font-extrabold',
        )}
      >
        {hasProfile ? (
          <Link
            to={`/joueurs/${slot.userId}`}
            title={`Voir le profil de ${slot.pseudo}`}
            className="hover:underline focus-visible:underline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-encre"
          >
            {slot.pseudo}
          </Link>
        ) : empty ? (
          slot.placeholder
        ) : (
          slot.pseudo
        )}
      </span>
      {slot.isFictional && <FictionalBadge />}
      {slot.score !== null && <span className="disp text-lg leading-none font-black">{slot.score}</span>}
      {slot.isWinner && <Icon name="check" size={16} strokeWidth={3.4} className="flex-none text-sarcelle" />}
    </div>
  )
}

/**
 * Un match. Si `onSelect` est donné (administrateur), un match prêt devient cliquable
 * pour désigner son vainqueur. Sinon, le pseudo de chaque joueur mène à son profil.
 */
export default function MatchCard({ match, onSelect }) {
  const clickable = Boolean(onSelect) && match.state === 'ready'

  if (match.state === 'bye') {
    const player = match.slots.find((s) => s.pseudo !== null)
    return (
      <div className="border-[3px] border-dashed border-sable bg-white">
        <Slot slot={{ ...player, isWinner: false }} linkable />
        <span className="block px-3 pb-2 text-[11px] font-extrabold tracking-widest text-gris-doux uppercase">
          Exempt · passe au tour suivant
        </span>
      </div>
    )
  }

  const content = (
    <>
      <div className="flex items-center justify-between gap-2 px-3 pt-2">
        <span className="text-[11px] font-extrabold tracking-widest text-gris-doux uppercase">{match.code}</span>
        {match.state === 'ready' && (
          <span className="disp cut-s bg-rouge px-2 py-0.5 text-sm leading-none font-extrabold text-white">À jouer</span>
        )}
      </div>
      <Slot slot={match.slots[0]} bordered linkable={!clickable} />
      <Slot slot={match.slots[1]} linkable={!clickable} />
    </>
  )

  if (!clickable) {
    return <div className="border-[3px] border-encre bg-white">{content}</div>
  }

  return (
    <button
      type="button"
      onClick={() => onSelect(match.id)}
      aria-label={`Désigner le vainqueur : ${match.slots[0].pseudo} contre ${match.slots[1].pseudo}`}
      className="block w-full cursor-pointer border-[3px] border-rouge bg-white text-left transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px] hover:shadow-[6px_6px_0_var(--color-rouge)] focus-visible:outline-4 focus-visible:outline-offset-2 focus-visible:outline-encre"
    >
      {content}
    </button>
  )
}
