import { Link } from 'react-router-dom'
import TournamentCard from '../components/tournaments/TournamentCard'
import Button from '../components/ui/Button'
import { useUserTournaments } from '../hooks/useUserTournaments'
import { getUpcoming } from '../lib/tournaments'

const WRAPPER = 'mx-auto flex w-full max-w-[1280px] flex-col gap-10 px-10 pt-12'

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

/** Tournois à venir auxquels l'utilisateur connecté est inscrit (page protégée par RequireAuth). */
export default function UpcomingPage() {
  const { data, loading, error, reload } = useUserTournaments()

  if (loading && !data) {
    return (
      <div className={WRAPPER}>
        <Message title="Chargement…" role="status" />
      </div>
    )
  }

  if (error) {
    return (
      <div className={WRAPPER}>
        <Message title="Oups" text={error.message} role="alert">
          <Button type="button" onClick={reload} className="h-[54px] px-6 text-2xl">
            Réessayer
          </Button>
        </Message>
      </div>
    )
  }

  const upcoming = getUpcoming(data)

  return (
    <div className={WRAPPER}>
      <section aria-labelledby="titre-a-venir" className="flex flex-col gap-6">
        <h2 id="titre-a-venir" className="disp text-[clamp(40px,5vw,60px)] leading-[0.95] font-black">
          Mes tournois à venir
          {upcoming.length > 0 && <span className="ml-3 text-gris-doux">({upcoming.length})</span>}
        </h2>

        {upcoming.length > 0 ? (
          <ul className="m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(320px,100%),1fr))] gap-8 p-0 pr-1.5">
            {upcoming.map((tournament) => (
              <li key={tournament.id}>
                <TournamentCard tournament={tournament} callToAction="Voir mon tournoi" />
              </li>
            ))}
          </ul>
        ) : (
          <Message title="Aucun tournoi à venir" text="Tu n'es inscrit à aucun tournoi qui n'a pas encore commencé.">
            <Button as={Link} to="/" className="h-[54px] px-6 text-2xl">
              Voir les tournois
            </Button>
          </Message>
        )}
      </section>
    </div>
  )
}