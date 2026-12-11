import { Link } from 'react-router-dom'
import { cx } from '../../lib/cx'
import { formatDate, formatRank } from '../../lib/history'
import Button from '../ui/Button'
import Icon from '../ui/Icon'
import Tag from '../ui/Tag'

/** Bloc de gauche : le classement final (or pour le 1er), ou « À venir ». */
function RankBadge({ entry }) {
  if (entry.status === 'upcoming') {
    return (
      <span className="disp cut-s inline-flex h-[72px] w-[84px] flex-none items-center justify-center bg-sarcelle-pale text-lg whitespace-nowrap leading-none font-black text-sarcelle-fonce">
        {entry.isRunning ? 'En cours' : 'À venir'}
      </span>
    )
  }

  if (entry.finalRank === null) {
    return (
      <span className="disp cut-s inline-flex h-[72px] w-[84px] flex-none items-center justify-center bg-sable text-lg whitespace-nowrap leading-none font-black text-encre">
        Terminé
      </span>
    )
  }

  const tone = entry.finalRank === 1 ? 'bg-or text-encre' : entry.finalRank <= 3 ? 'bg-encre text-white' : 'bg-sable text-encre'
  return (
    <span className={cx('disp cut-s inline-flex h-[72px] w-[84px] flex-none items-center justify-center text-[40px] leading-none font-black', tone)}>
      {formatRank(entry.finalRank)}
    </span>
  )
}

export default function HistoryItem({ entry }) {
  return (
    <li className="flex flex-wrap items-center gap-5 border-2 border-encre bg-white px-6 py-5 transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px] hover:shadow-[6px_6px_0_var(--color-rouge)]">
      <RankBadge entry={entry} />

      <div className="flex min-w-0 flex-[1_1_280px] flex-col gap-2">
        <h3 className="disp text-[32px] leading-none font-black break-words">{entry.name}</h3>
        <div className="flex flex-wrap items-center gap-x-4 gap-y-1.5 text-sm font-semibold text-gris-texte">
          {entry.category && <Tag className="px-2.5 py-0.5 text-base">{entry.category}</Tag>}
          {entry.date && (
            <span className="inline-flex items-center gap-1.5">
              <Icon name="calendar" size={16} /> {formatDate(entry.date)}
            </span>
          )}
          <span className="inline-flex items-center gap-1.5">
            <Icon name="users" size={16} /> {entry.playerCount} joueurs
          </span>
          {entry.seed !== null && <span>Tête de série n° {entry.seed}</span>}
        </div>
      </div>

      {entry.tournamentId && (
        <Button as={Link} to={`/tournois/${entry.tournamentId}`} variant="soft" className="h-12 px-5 text-xl">
          Voir le tournoi <Icon name="arrowRight" size={20} strokeWidth={3} />
        </Button>
      )}
    </li>
  )
}