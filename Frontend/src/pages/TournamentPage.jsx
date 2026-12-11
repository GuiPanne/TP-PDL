import { Link, useParams } from 'react-router-dom'
import AboutSection from '../components/tournament/AboutSection'
import FactCards from '../components/tournament/FactCards'
import PlayersSection from '../components/tournament/PlayersSection'
import RegistrationPanel from '../components/tournament/RegistrationPanel'
import RunSection from '../components/tournament/RunSection'
import SectionNav from '../components/tournament/SectionNav'
import TournamentHero from '../components/tournament/TournamentHero'
import Button from '../components/ui/Button'
import { useAuth } from '../hooks/useAuth'
import { useRegistration } from '../hooks/useRegistration'
import { useTournament } from '../hooks/useTournament'
import { useTournamentPlayers } from '../hooks/useTournamentPlayers'
import { useTournamentRun } from '../hooks/useTournamentRun'
import { getStatus, isStarted } from '../lib/tournaments'

function Message({ title, children }) {
  return (
    <div className="mx-auto flex max-w-[1280px] flex-col items-start gap-6 px-10 py-20">
      <h1 className="disp text-7xl font-black">{title}</h1>
      {children && <p className="text-lg font-semibold text-gris-texte">{children}</p>}
      <Button as={Link} to="/" className="px-[34px] py-4 text-[26px] font-black">
        Retour aux tournois
      </Button>
    </div>
  )
}

export default function TournamentPage() {
  const { id } = useParams()
  const { data: tournament, loading, error, reload } = useTournament(id)
  const players = useTournamentPlayers(id)
  const { user, isAuthenticated } = useAuth()
  // Inscription ou désinscription : le nombre d'inscrits et la liste changent.
  const refresh = () => {
    reload()
    players.reload()
  }
  const registration = useRegistration(id, refresh)
  const run = useTournamentRun(tournament, reload)

  if (!tournament) {
    if (loading) return <Message title="Chargement…" />
    if (error?.status === 404) return <Message title="Tournoi introuvable" />
    return <Message title="Tournoi indisponible">{error?.message}</Message>
  }

  const me = user ? (players.data?.find((player) => player.userId === user.id) ?? null) : null
  // L'organisateur (le compte qui a créé le tournoi) et les administrateurs le gèrent.
  const canManage = Boolean(user) && (user.isAdmin || tournament.organizerId === user.id)

  return (
    <>
      <section
        aria-label="Présentation du tournoi"
        className="mx-auto flex w-full max-w-[1280px] flex-col gap-3.5 px-10"
      >
        <TournamentHero tournament={tournament} status={getStatus(tournament)} />
        <FactCards tournament={tournament} />
      </section>

      <div className="mx-auto flex w-full max-w-[1280px] flex-wrap items-start gap-11 px-10 pt-16">
        <div className="flex min-w-0 flex-[999_1_600px] flex-col gap-[72px]">
          <SectionNav />
          <AboutSection tournament={tournament} />
          <PlayersSection
            tournament={tournament}
            players={players}
            currentUserId={user?.id ?? null}
            canManageFictional={canManage && !isStarted(tournament)}
            onRosterChanged={reload}
          />
          <RunSection tournament={tournament} run={run} canManage={canManage} />
        </div>

        <RegistrationPanel
          tournament={tournament}
          mySeed={me ? (me.seed ?? 0) : null}
          isAuthenticated={isAuthenticated}
          onRegister={registration.register}
          onUnregister={registration.unregister}
          pending={registration.pending}
          error={registration.error}
          closed={isStarted(tournament)}
        />
      </div>
    </>
  )
}
