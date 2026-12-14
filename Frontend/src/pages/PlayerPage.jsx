import { Link, Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import FictionalBadge from '../components/ui/FictionalBadge'
import HistoryItem from '../components/profile/HistoryItem'
import HistoryStats from '../components/profile/HistoryStats'
import Avatar from '../components/ui/Avatar'
import Button from '../components/ui/Button'
import Icon from '../components/ui/Icon'
import SpeedLines from '../components/ui/SpeedLines'
import Tag from '../components/ui/Tag'
import { useAuth } from '../hooks/useAuth'
import { usePlayerProfile } from '../hooks/usePlayerProfile'
import { getHistoryStats } from '../lib/history'

const WRAPPER = 'mx-auto flex w-full max-w-[1280px] flex-col gap-10 px-10'

/** Bloc centré à bordure en pointillés : chargement, erreur ou liste vide. */
function Message({ title, text, role, children }) {
  return (
    <div className="flex flex-col items-center gap-4 border-2 border-dashed border-encre bg-white px-6 py-14 text-center">
      <h3 role={role} className="disp text-[40px] font-black">
        {title}
      </h3>
      {text && <p className="text-base font-semibold text-gris-texte">{text}</p>}
      {children}
    </div>
  )
}

function BackLink() {
  const navigate = useNavigate()
  const location = useLocation()
  const className =
    'disp inline-flex min-h-11 items-center gap-2 self-start text-xl font-extrabold text-gris-texte transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px]'

  // Arrivé depuis une autre page du site : on y retourne ; sinon (lien direct) on va à la liste des tournois.
  if (location.key !== 'default') {
    return (
      <button type="button" onClick={() => navigate(-1)} className={`${className} cursor-pointer border-0 bg-transparent p-0`}>
        <Icon name="arrowLeft" strokeWidth={3} /> Retour
      </button>
    )
  }
  return (
    <Link to="/" className={className}>
      <Icon name="arrowLeft" strokeWidth={3} /> Tous les tournois
    </Link>
  )
}

function PlayerProfile({ playerId }) {
  const { data: profile, loading, error, reload } = usePlayerProfile(playerId)

  if (loading && !profile) {
    return (
      <div className={WRAPPER}>
        <Message title="Chargement…" role="status" />
      </div>
    )
  }

  if (error) {
    return (
      <div className={WRAPPER}>
        <BackLink />
        <Message title={error.status === 404 ? 'Joueur introuvable' : 'Oups'} text={error.message} role="alert">
          {error.status !== 404 && (
            <Button type="button" onClick={reload} className="h-[54px] px-6 text-2xl">
              Réessayer
            </Button>
          )}
        </Message>
      </div>
    )
  }

  return (
    <>
      <section aria-label="Profil du joueur" className="mx-auto flex w-full max-w-[1280px] flex-col gap-3.5 px-10">
        <BackLink />

        <div className="cut-xl relative flex animate-rise flex-wrap items-center gap-8 overflow-hidden bg-encre px-14 pt-[52px] pb-[100px] text-white">
          <SpeedLines />

          <span className="cut-m relative bg-white p-1">
            <Avatar user={{ pseudo: profile.pseudo }} size={124} cut="cut-m-in" />
          </span>

          <div className="relative flex min-w-0 flex-[1_1_320px] flex-col items-start gap-4">
            <Tag tone="verre" className="px-4 py-[7px] text-lg">Joueur</Tag>
            <h1 className="disp text-[clamp(56px,7vw,104px)] leading-[0.85] font-black break-words">{profile.pseudo}</h1>
            {profile.isFictional && <FictionalBadge className="text-sm" />}
          </div>
        </div>
      </section>

      <div className={`${WRAPPER} pt-12`}>
        <HistoryStats stats={getHistoryStats(profile.history)} />

        <section aria-labelledby="titre-historique-joueur" className="flex flex-col gap-6">
          <h2 id="titre-historique-joueur" className="disp text-[clamp(40px,5vw,60px)] leading-[0.95] font-black">
            Tournois joués
          </h2>

          {profile.history.length > 0 ? (
            <ul className="m-0 flex list-none flex-col gap-3.5 p-0 pr-1.5">
              {profile.history.map((entry) => (
                <HistoryItem key={entry.id} entry={entry} />
              ))}
            </ul>
          ) : (
            <Message title="Aucun tournoi terminé" text="Ce joueur n'a pas encore terminé de tournoi." />
          )}
        </section>
      </div>
    </>
  )
}

/** Profil d'un autre joueur : ses chiffres clés et l'historique de ses tournois terminés (page protégée par RequireAuth). */
export default function PlayerPage() {
  const { id } = useParams()
  const { user } = useAuth()
  const playerId = Number(id)

  if (!Number.isInteger(playerId) || playerId <= 0) return <Navigate to="/" replace />
  // Son propre profil, c'est l'espace personnel.
  if (playerId === user.id) return <Navigate to="/profil/historique" replace />

  return <PlayerProfile playerId={playerId} />
}
