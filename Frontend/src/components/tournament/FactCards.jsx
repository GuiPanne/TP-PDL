import { formatDay, formatDayTime, formatTime } from '../../lib/dates'
import { getFormatLabel } from '../../lib/tournamentForm'
import Icon from '../ui/Icon'

const FORMAT_NOTES = {
  losers: 'Les battus continuent dans le loser bracket.',
  groups: 'Les meilleurs de chaque poule se qualifient.',
  direct: 'Un match perdu et le tournoi est terminé.',
}

/** Les cartes (date, format, joueurs, lieu) qui chevauchent le bandeau. Le lieu n'apparaît que s'il est connu. */
export default function FactCards({ tournament: t }) {
  const facts = [
    {
      label: 'Date et heure',
      value: t.startsAt ? formatDay(t.startsAt) : 'À venir',
      sub: t.startsAt
        ? `${formatTime(t.startsAt)}${t.endsAt ? ` · fin ${formatDayTime(t.endsAt)}` : ''}`
        : "La date n'est pas encore communiquée.",
      icon: 'calendar',
      iconClass: 'bg-rouge text-white',
    },
    {
      label: 'Format',
      value: getFormatLabel(t),
      sub: t.hasLosersBracket ? FORMAT_NOTES.losers : t.hasGroups ? FORMAT_NOTES.groups : FORMAT_NOTES.direct,
      icon: 'format',
      iconClass: 'bg-encre text-white',
    },
    {
      label: 'Joueurs',
      value: `${t.capacity} joueurs`,
      sub: 'Inscription solo.',
      icon: 'users',
      iconClass: 'bg-or text-encre',
    },
  ]
  if (t.location) {
    facts.push({ label: 'Lieu', value: t.location, sub: '', icon: 'pin', iconClass: 'bg-sarcelle text-white' })
  }

  return (
    <div className="relative -mt-24 grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-[26px] px-9 pb-2">
      {facts.map((f) => (
        <div
          key={f.label}
          className="drop-shadow-fait transition duration-300 hover:-translate-x-[5px] hover:-translate-y-[5px] hover:drop-shadow-fait-hover"
        >
          <div className="cut-l h-full bg-encre p-0.5">
            <div className="cut-l-in flex h-full flex-col gap-3.5 bg-white p-6">
              <span className={`cut-s inline-flex h-[46px] w-[54px] items-center justify-center ${f.iconClass}`}>
                <Icon name={f.icon} size={26} />
              </span>
              <div className="flex flex-col gap-1">
                <span className="text-xs font-extrabold tracking-widest text-gris-doux uppercase">{f.label}</span>
                <span className="disp text-[40px] leading-[0.95] font-black break-words">{f.value}</span>
                {f.sub && <span className="text-sm leading-[1.45] font-semibold text-gris-texte">{f.sub}</span>}
              </div>
            </div>
          </div>
        </div>
      ))}
    </div>
  )
}
