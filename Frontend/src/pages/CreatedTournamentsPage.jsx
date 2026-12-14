import { Link } from 'react-router-dom'
import TournamentCard from '../components/tournaments/TournamentCard'
import Button from '../components/ui/Button'
import Tag from '../components/ui/Tag'
import { useCreatedTournaments } from '../hooks/useCreatedTournaments'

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

/** Tournois créés par l'utilisateur connecté, quel que soit leur statut (page protégée par RequireAuth). */
export default function CreatedTournamentsPage() {
  const { data, loading, error, reload } = useCreatedTournaments()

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

  const created = data ?? []

  return (
    <div className={WRAPPER}>
      <section aria-labelledby="titre-crees" className="flex flex-col gap-6">
        <h2 id="titre-crees" className="disp text-[clamp(40px,5vw,60px)] leading-[0.95] font-black">
          Mes tournois créés
          {created.length > 0 && <span className="ml-3 text-gris-doux">({created.length})</span>}
        </h2>

        {created.length > 0 ? (
          <ul className="m-0 grid list-none grid-cols-[repeat(auto-fill,minmax(min(320px,100%),1fr))] gap-8 p-0 pr-1.5">
            {created.map((tournament) => (
              <li key={tournament.id} className="flex flex-col gap-2.5">
                {/* Un tournoi privé n'apparaît pas dans la liste publique : on le signale ici. */}
                {!tournament.isPublic && (
                  <Tag tone="or" className="self-start px-2.5 py-0.5 text-base">
                    Privé
                  </Tag>
                )}
                <TournamentCard tournament={tournament} callToAction="Gérer mon tournoi" />
              </li>
            ))}
          </ul>
        ) : (
          <Message title="Aucun tournoi créé" text="Tu n'as encore créé aucun tournoi.">
            <Button as={Link} to="/tournois/nouveau" className="h-[54px] px-6 text-2xl">
              Créer un tournoi
            </Button>
          </Message>
        )}
      </section>
    </div>
  )
}