import { Link } from 'react-router-dom'
import Icon from '../ui/Icon'
import SpeedLines from '../ui/SpeedLines'
import StatusBadge from '../ui/StatusBadge'
import Tag from '../ui/Tag'
import Trophy from '../ui/Trophy'

const STATUS_LABELS = { open: 'Inscriptions ouvertes', soon: 'Bientôt complet', full: 'Complet', running: 'Tournoi en cours', finished: 'Tournoi terminé' }

/** Bandeau sombre en haut de la page d'un tournoi. */
export default function TournamentHero({ tournament: t, status }) {
  return (
    <>
      <Link
        to="/"
        className="disp inline-flex min-h-11 items-center gap-2 self-start text-xl font-extrabold text-gris-texte transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px]"
      >
        <Icon name="arrowLeft" strokeWidth={3} /> Tous les tournois
      </Link>

      <div className="cut-xl relative flex animate-rise flex-wrap items-center gap-6 overflow-hidden bg-encre px-14 pt-[52px] pb-[150px] text-white">
        <SpeedLines />

        <div className="relative flex min-w-0 flex-[1_1_480px] flex-col gap-6">
          <div className="flex flex-wrap items-center gap-2.5">
            <Tag tone="verre" className="px-4 py-[7px] text-lg">{t.category}</Tag>
            <StatusBadge status={status} label={STATUS_LABELS[status]} pulse={status === 'open'} />
          </div>

          <h1 className="disp text-[clamp(64px,8.6vw,136px)] leading-[0.82] font-black">
            {t.title} {t.highlight && <span className="text-rouge-clair">{t.highlight}</span>}
          </h1>

          <p className="max-w-[500px] text-[19px] leading-[1.55] text-[#f1e8e6]">{t.summary}</p>
        </div>

        <div className="relative min-w-[300px] flex-[0_1_440px]">
          <Trophy />
        </div>
      </div>
    </>
  )
}