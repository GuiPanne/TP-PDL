import { Link } from 'react-router-dom'
import { formatDayTime } from '../../lib/dates'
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

function Confirmation({ detail }) {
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
        <span className="text-sm font-bold">{detail}</span>
      </div>
    </div>
  )
}

/**
 * Bloc d'inscription : places, jauge (si le nombre d'inscrits est connu), bouton.
 * `mySeed` : place du compte connecté s'il est inscrit, null sinon (0 si sa place est inconnue).
 * `closed` : le tournoi est lancé, on ne peut plus s'inscrire ni se désinscrire.
 * `pending` : une inscription ou désinscription est en cours ; `error` : message du refus de l'API.
 */
export default function RegistrationPanel({
  tournament: t,
  mySeed = null,
  isAuthenticated = false,
  onRegister,
  onUnregister,
  pending = false,
  error = null,
  closed = false,
}) {
  const isRegistered = mySeed !== null
  const left = getPlacesLeft(t)
  const status = getStatus(t)
  const isFull = status === 'full' && !isRegistered
  const isUnavailable = isFull || closed || pending
  const deadline = t.registrationDeadline ?? t.startsAt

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
              <span className="disp text-[104px] leading-[0.85] font-black">{left ?? t.capacity}</span>
              <span className="text-lg font-extrabold text-gris-texte">
                {left === null ? (t.capacity > 1 ? 'places au total' : 'place au total') : placesLeftUnit(left)}
              </span>
            </div>

            {left !== null && (
              <div className="flex flex-col gap-2.5">
                <strong className="text-[15px] font-extrabold">
                  {t.registered} / {t.capacity} inscrits
                </strong>
                <ProgressBar percent={getFillPercent(t)} className="h-3" />
              </div>
            )}

            {deadline && (
              <div className="flex items-center gap-3 bg-sable px-4 py-3.5 text-[15px] font-bold">
                <Icon name="clock" size={22} className="flex-none" />
                {t.registrationDeadline ? 'Clôture le' : 'Début le'} {formatDayTime(deadline)}
              </div>
            )}

            {isRegistered ? (
              <div className="flex flex-col gap-3.5">
                <Confirmation detail={mySeed > 0 ? `Place n° ${mySeed} sur ${t.capacity}` : `Tournoi de ${t.capacity} joueurs`} />
                {!closed && (
                  <Button
                    variant="soft"
                    onClick={onUnregister}
                    disabled={pending}
                    className="h-[54px] text-[22px] disabled:cursor-not-allowed disabled:opacity-50"
                  >
                    {pending ? 'Désinscription…' : 'Annuler mon inscription'}
                  </Button>
                )}
              </div>
            ) : isAuthenticated ? (
              <Button
                onClick={onRegister}
                disabled={isUnavailable}
                className="h-[66px] text-3xl font-black disabled:cursor-not-allowed disabled:opacity-50"
              >
                {closed ? 'Inscriptions closes' : isFull ? 'Tournoi complet' : pending ? 'Inscription…' : "S'inscrire au tournoi"}
                {!isUnavailable && <Icon name="arrowRight" size={26} strokeWidth={3} />}
              </Button>
            ) : (
              <div className="flex flex-col gap-3.5">
                <Button
                  as={Link}
                  to="/connexion"
                  className="h-[66px] text-3xl font-black"
                >
                  Se connecter pour s'inscrire
                  <Icon name="arrowRight" size={26} strokeWidth={3} />
                </Button>
                <p className="text-center text-sm leading-normal font-semibold text-gris-texte">
                  Pas encore de compte ?{' '}
                  <Link to="/inscription" className="font-extrabold text-rouge-profond underline">
                    Inscris-toi sur le site
                  </Link>
                </p>
              </div>
            )}

            {error && (
              <p role="alert" className="text-center text-sm font-bold text-rouge-profond">
                {error}
              </p>
            )}
          </div>
        </div>
      </div>
    </aside>
  )
}
