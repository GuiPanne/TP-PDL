import { Link } from 'react-router-dom'
import { useCountdown } from '../../hooks/useCountdown'
import { formatPlacesLeft, formatStart, getFillPercent, getPlacesLeft } from '../../lib/tournaments'
import Button from '../ui/Button'
import Icon from '../ui/Icon'
import ProgressBar from '../ui/ProgressBar'
import SpeedLines from '../ui/SpeedLines'
import StatusBadge from '../ui/StatusBadge'
import Tag from '../ui/Tag'
import Trophy from '../ui/Trophy'

function CountdownBox({ value, unit, red }) {
  return (
    <div className={`cut-s px-0.5 pt-2.5 pb-2 text-center text-white ${red ? 'bg-rouge' : 'bg-encre'}`}>
      <div className="disp text-[38px] leading-[38px] font-black tabular-nums">{value}</div>
      <div className={`mt-1 text-[10px] font-extrabold tracking-widest uppercase ${red ? '' : 'text-sable'}`}>
        {unit}
      </div>
    </div>
  )
}

/** Grand bandeau « À la une » en haut de la liste : le prochain tournoi ouvert. */
export default function FeaturedTournament({ tournament: t }) {
  // Sans date de clôture des inscriptions, on compte jusqu'au début du tournoi.
  const target = t.registrationDeadline ?? t.startsAt
  const time = useCountdown(target)
  const placesLeft = getPlacesLeft(t)

  return (
    <section aria-label="Tournoi à la une" className="mx-auto mt-1 w-full max-w-[1280px] px-10">
      <div className="cut-xl relative flex animate-rise flex-wrap items-center gap-6 overflow-hidden bg-encre px-14 pt-14 pb-[72px] text-white">
        <SpeedLines />

        <div className="relative flex min-w-0 flex-[1_1_500px] flex-col gap-6">
          <div className="flex flex-wrap items-center gap-2.5">
            <Tag tone="or" className="px-4 py-[7px] text-lg font-black">À la une</Tag>
            {t.category && <Tag tone="verre" className="px-4 py-[7px] text-lg">{t.category}</Tag>}
            <StatusBadge status="open" label="Inscriptions ouvertes" pulse />
          </div>

          <h1 className="disp text-[clamp(60px,7.4vw,116px)] leading-[0.84] font-black break-words">{t.title}</h1>

          {t.description && <p className="max-w-[440px] text-lg leading-[1.55] text-[#f1e8e6]">{t.description}</p>}

          <div className="flex flex-wrap gap-x-7 gap-y-3 text-[15px] font-bold">
            <span className="inline-flex items-center gap-2">
              <Icon name="calendar" /> {formatStart(t)}
            </span>
            {t.location && (
              <span className="inline-flex items-center gap-2">
                <Icon name="pin" /> {t.location}
              </span>
            )}
          </div>

          <div className="mt-1">
            <Button as={Link} to={`/tournois/${t.id}`} className="px-[34px] py-4 text-[26px] font-black">
              Voir le tournoi <Icon name="arrowRight" size={24} strokeWidth={3} />
            </Button>
          </div>
        </div>

        <div className="relative flex min-w-[300px] flex-[0_1_460px] flex-col gap-1.5">
          <Trophy />
          <div className="drop-shadow-accent">
            <div className="cut-l flex flex-col gap-[18px] bg-white px-6 py-[22px] text-encre">
              {target && (
                <div className="flex flex-col gap-2.5">
                  <span className="text-xs font-extrabold tracking-[0.12em] text-gris-doux uppercase">
                    {t.registrationDeadline ? 'Clôture des inscriptions dans' : 'Début du tournoi dans'}
                  </span>
                  <div className="grid grid-cols-4 gap-2">
                    <CountdownBox value={time.jours} unit="jours" />
                    <CountdownBox value={time.heures} unit="heures" />
                    <CountdownBox value={time.min} unit="min" />
                    <CountdownBox value={time.sec} unit="sec" red />
                  </div>
                </div>
              )}

              <div className="flex flex-col gap-2">
                {placesLeft === null ? (
                  <strong className="inline-flex items-center gap-2.5 text-[15px] font-extrabold">
                    <Icon name="users" size={20} /> {t.capacity} joueurs
                  </strong>
                ) : (
                  <>
                    <div className="flex items-baseline justify-between text-[15px]">
                      <strong className="font-extrabold">
                        {t.registered} / {t.capacity} joueurs
                      </strong>
                      <span className="font-bold text-gris-doux">{formatPlacesLeft(placesLeft)}</span>
                    </div>
                    <ProgressBar percent={getFillPercent(t)} className="h-3" />
                  </>
                )}
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>
  )
}
