import { Link, useParams } from 'react-router-dom'
import AboutSection from '../components/tournament/AboutSection'
import BracketSection from '../components/tournament/BracketSection'
import FactCards from '../components/tournament/FactCards'
import PlayersSection from '../components/tournament/PlayersSection'
import RegistrationPanel from '../components/tournament/RegistrationPanel'
import RulesSection from '../components/tournament/RulesSection'
import SectionNav from '../components/tournament/SectionNav'
import TournamentHero from '../components/tournament/TournamentHero'
import Button from '../components/ui/Button'
import { useRegistration } from '../hooks/useRegistration'
import { getStatus, getTournamentById } from '../lib/tournaments'

function NotFound() {
  return (
    <div className="mx-auto flex max-w-[1280px] flex-col items-start gap-6 px-10 py-20">
      <h1 className="disp text-7xl font-black">Tournoi introuvable</h1>
      <Button as={Link} to="/" className="px-[34px] py-4 text-[26px] font-black">
        Retour aux tournois
      </Button>
    </div>
  )
}

export default function TournamentPage() {
  const { id } = useParams()
  const { isRegistered, register, unregister } = useRegistration()
  const tournament = getTournamentById(id)

  if (!tournament) return <NotFound />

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
          <RulesSection />
          <PlayersSection tournament={tournament} isRegistered={isRegistered} />
          <BracketSection tournament={tournament} />
        </div>

        <RegistrationPanel
          tournament={tournament}
          isRegistered={isRegistered}
          onRegister={register}
          onUnregister={unregister}
        />
      </div>
    </>
  )
}