import { Link } from 'react-router-dom'
import { CATEGORY_PATTERNS, DEFAULT_PATTERN, STATUS } from '../../lib/status'
import { formatPlacesLeft, formatStart, getFillPercent, getPlacesLeft, getStatus } from '../../lib/tournaments'
import Icon from '../ui/Icon'
import ProgressBar from '../ui/ProgressBar'
import StatusBadge from '../ui/StatusBadge'

// Texte du bas de carte selon le statut (par défaut : « Rejoindre »).
const CALL_TO_ACTION = { full: 'Complet', running: 'Suivre', finished: 'Résultats' }

/** `callToAction` remplace le texte du bas de carte (ex. quand l'utilisateur est déjà inscrit). */
export default function TournamentCard({ tournament: t, callToAction }) {
  const status = getStatus(t)
  const placesLeft = getPlacesLeft(t)

  return (
    // `group` : au survol de la carte, ses enfants réagissent (bordure, flèche).
    <Link
      to={`/tournois/${t.id}`}
      className="group block drop-shadow-carte transition duration-300 hover:-translate-x-1.5 hover:-translate-y-1.5 hover:drop-shadow-carte-hover"
    >
      <div className="cut-l h-full bg-encre p-0.5 transition-colors group-hover:bg-rouge">
        <div className="cut-l-in flex h-full flex-col bg-white">
          <div className="relative h-[150px]" style={CATEGORY_PATTERNS[t.category] ?? DEFAULT_PATTERN}>
            {t.category && (
              <span className="disp absolute top-0 left-0 bg-encre py-2 pr-[18px] pl-4 text-[19px] font-extrabold text-white">
                {t.category}
              </span>
            )}
            <StatusBadge status={status} className="absolute top-3.5 right-[30px] text-xs tracking-wide uppercase" />
          </div>

          <div className="flex flex-1 flex-col gap-4 px-[22px] pt-[22px] pb-6">
            <h3 className="disp text-[38px] leading-[0.95] font-black">{t.title}</h3>

            <div className="flex flex-col gap-2 text-[15px] font-semibold text-gris-texte">
              <span className="inline-flex items-center gap-2.5">
                <Icon name="calendar" size={18} /> {formatStart(t)}
              </span>
              {t.location && (
                <span className="inline-flex items-center gap-2.5">
                  <Icon name="pin" size={18} /> {t.location}
                </span>
              )}
            </div>

            <div className="mt-auto flex flex-col gap-[9px]">
              {placesLeft === null ? (
                <strong className="inline-flex items-center gap-2.5 text-sm font-extrabold">
                  <Icon name="users" size={18} /> {t.capacity} joueurs
                </strong>
              ) : (
                <>
                  <div className="flex items-baseline justify-between text-sm">
                    <strong className="font-extrabold">
                      {t.registered} / {t.capacity} inscrits
                    </strong>
                    <span className="font-bold text-gris-doux">{formatPlacesLeft(placesLeft)}</span>
                  </div>
                  <ProgressBar percent={getFillPercent(t)} barClass={STATUS[status].bar} className="h-2.5" />
                </>
              )}
            </div>

            <div className="flex items-center gap-[18px] border-t-2 border-sable pt-4">
              <span className="disp text-[30px] leading-none font-black">{callToAction ?? CALL_TO_ACTION[status] ?? 'Rejoindre'}</span>
              <span className="cut-s ml-auto inline-flex h-12 w-[58px] items-center justify-center bg-rouge text-white transition duration-300 group-hover:translate-x-2 group-hover:bg-encre">
                <Icon name="arrowRight" size={24} strokeWidth={3} />
              </span>
            </div>
          </div>
        </div>
      </div>
    </Link>
  )
}