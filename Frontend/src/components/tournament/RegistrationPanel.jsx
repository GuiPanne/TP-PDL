import { getFillPercent, getPlacesLeft, getStatus, placesLeftUnit } from '../../lib/tournaments'
import Button from '../ui/Button'
import Icon from '../ui/Icon'
import ProgressBar from '../ui/ProgressBar'
import StatusBadge from '../ui/StatusBadge'
import Tag from '../ui/Tag'

// Petites pastilles qui jaillissent quand on s'inscrit.
const BURST_COLORS = ['bg-rouge', 'bg-encre', 'bg-or', 'bg-sarcelle']
const BURST = Array.from({ length: 10 }, (_, i) => {
  const angle = ((i * 36 + 12) * Math.PI) / 180
  const dist = 70 + (i % 3) * 26
  return {
    dx: `${Math.round(Math.cos(angle) * dist)}px`,
    dy: `${Math.round(Math.sin(angle) * dist)}px`,
    color: BURST_COLORS[i % 4],
  }
})

function Confirmation({ place, capacity }) {
  return (
    <div className="cut-m relative flex animate-pop items-center gap-3.5 bg-sarcelle py-[18px] pr-5 pl-[22px] text-white">
      {BURST.map((b, i) => (
        <span
          key={i}
          className={`absolute top-1/2 left-9 size-2.5 animate-burst ${b.color}`}
          style={{ '--dx': b.dx, '--dy': b.dy }}
        />
      ))}
      <span className="cut-s relative inline-flex h-11 w-12 flex-none items-center justify-center bg-white text-sarcelle">
        <Icon name="check" size={26} strokeWidth={3.4} />
      </span>
      <div className="relative flex flex-col">
        <strong className="disp text-3xl leading-none font-black">Tu es inscrit·e !</strong>
        <span className="text-sm font-bold">Place n° {place} sur {capacity}</span>
      </div>
    </div>
  )
}

/** Bloc d'inscription : places restantes, jauge, bouton. */
export default function RegistrationPanel({ tournament: t, isRegistered, onRegister, onUnregister, closed = false }) {
  const extra = isRegistered ? 1 : 0
  const left = getPlacesLeft(t, extra)
  const status = getStatus(t)
  const isFull = status === 'full' && !isRegistered
  const isUnavailable = isFull || (closed && !isRegistered)

  return (
    <aside id="inscription" aria-label="Inscription" className="max-w-[430px] min-w-0 flex-[1_1_340px] pr-2.5">
      <div className="drop-shadow-panneau">
        <div className="cut-l bg-encre p-0.5">
          <div className="cut-l-in flex flex-col gap-[22px] bg-white p-8">
            <div className="flex items-center justify-between gap-3">
              <Tag tone="rouge" className="px-3.5 py-[5px] text-xl font-black">Inscription</Tag>
              <StatusBadge status={status} tone="sarcelle" pulse={status === 'open'} className="py-2" />
            </div>

            <div className="flex items-baseline gap-3">
              <span className="disp text-[104px] leading-[0.85] font-black">{left}</span>
              <span className="text-lg font-extrabold text-gris-texte">{placesLeftUnit(left)}</span>
            </div>

            <div className="flex flex-col gap-2.5">
              <strong className="text-[15px] font-extrabold">
                {t.registered + extra} / {t.capacity} inscrits
              </strong>
              <ProgressBar percent={getFillPercent(t, extra)} className="h-3" />
            </div>

            <div className="flex items-center gap-3 bg-sable px-4 py-3.5 text-[15px] font-bold">
              <Icon name="clock" size={22} className="flex-none" />
              Clôture le {t.registrationDeadlineLabel}
            </div>

            {isRegistered ? (
              <div className="flex flex-col gap-3.5">
                <Confirmation place={t.registered + 1} capacity={t.capacity} />
                <Button variant="soft" onClick={onUnregister} className="h-[54px] text-[22px]">
                  Annuler mon inscription
                </Button>
              </div>
            ) : (
              <div className="flex flex-col gap-3.5">
                <Button
                  onClick={onRegister}
                  disabled={isUnavailable}
                  className="h-[66px] text-3xl font-black disabled:cursor-not-allowed disabled:opacity-50"
                >
                  {closed ? 'Inscriptions closes' : isFull ? 'Tournoi complet' : "S'inscrire au tournoi"}
                  {!isUnavailable && <Icon name="arrowRight" size={26} strokeWidth={3} />}
                </Button>
                <p className="text-center text-sm leading-normal font-semibold text-gris-texte">
                  Tu dois être connecté·e pour valider ton inscription.{' '}
                  <a href="#" className="font-extrabold text-rouge-profond underline">
                    Connexion
                  </a>
                </p>
              </div>
            )}

            <p className="border-t-2 border-sable pt-[18px] text-[13px] leading-normal font-semibold text-gris-doux">
              Tu peux annuler ton inscription jusqu'au {t.cancellationDeadlineLabel}.
            </p>
          </div>
        </div>
      </div>
    </aside>
  )
}