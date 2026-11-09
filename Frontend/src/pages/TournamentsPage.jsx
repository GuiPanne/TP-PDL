import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import FeaturedTournament from '../components/tournaments/FeaturedTournament'
import Ticker from '../components/tournaments/Ticker'
import TournamentCard from '../components/tournaments/TournamentCard'
import TournamentFilters from '../components/tournaments/TournamentFilters'
import Tag from '../components/ui/Tag'
import { useAuth } from '../hooks/useAuth'
import { useTournaments } from '../hooks/useTournaments'
import { getStatus, matchesSearch } from '../lib/tournaments'

const NO_TOURNAMENTS = []
const isOpen = (t) => ['open', 'soon'].includes(getStatus(t))

function Notice({ title, children, role }) {
  return (
    <div role={role} className="flex flex-col items-center gap-2 border-2 border-dashed border-encre bg-white px-6 py-14 text-center">
      <h3 className="disp text-[40px] font-black">{title}</h3>
      <p className="text-base font-semibold text-gris-texte">{children}</p>
    </div>
  )
}

export default function TournamentsPage() {
  const { data, loading, error } = useTournaments()
  const { user } = useAuth()
  const [query, setQuery] = useState('')
  const [category, setCategory] = useState('Toutes')

  const tournaments = data ?? NO_TOURNAMENTS
  // À la une : le prochain tournoi encore ouvert aux inscriptions (l'API les trie par date de début).
  const openTournaments = useMemo(() => tournaments.filter(isOpen), [tournaments])
  const featured = openTournaments[0]
  const others = useMemo(() => tournaments.filter((t) => t !== featured), [tournaments, featured])
  const categories = useMemo(() => [...new Set(others.map((t) => t.category).filter(Boolean))], [others])

  const visible = useMemo(
    () => others.filter((t) => (category === 'Toutes' || t.category === category) && matchesSearch(t, query)),
    [others, category, query],
  )

  return (
    <>
      <Ticker tournaments={openTournaments} />
      {featured && <FeaturedTournament tournament={featured} />}

      <section
        aria-labelledby="titre-liste"
        className="mx-auto flex w-full max-w-[1280px] flex-col gap-7 px-10 pt-20"
      >
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div className="flex flex-col items-start gap-2.5">
            <Tag tone="rouge" className="px-3.5 py-[5px] text-lg font-black">Prochaines compétitions</Tag>
            <h2 id="titre-liste" className="disp text-[clamp(52px,6vw,84px)] leading-[0.9] font-black">
              Tous les tournois
            </h2>
          </div>
          <span className="disp cut-m bg-encre px-6 py-2.5 text-2xl font-black text-white">
            {tournaments.length} {tournaments.length > 1 ? 'tournois' : 'tournoi'}
          </span>
        </div>

        {loading && <Notice title="Chargement…" role="status">Récupération des tournois ouverts.</Notice>}
        {error && <Notice title="Tournois indisponibles" role="alert">{error.message}</Notice>}

        {!loading && !error && tournaments.length === 0 && (
          <Notice title="Aucun tournoi" role="status">
            Aucun tournoi n'a encore été créé.{' '}
            {user?.isAdmin && (
              <Link to="/tournois/nouveau" className="font-extrabold text-rouge-profond underline">
                Créer un tournoi
              </Link>
            )}
          </Notice>
        )}

        {others.length > 0 && (
          <>
            <TournamentFilters
              query={query}
              onQueryChange={setQuery}
              categories={categories}
              category={category}
              onCategoryChange={setCategory}
            />

            <div className="mt-2.5 grid grid-cols-[repeat(auto-fit,minmax(min(340px,100%),1fr))] gap-x-[30px] gap-y-[34px] pr-2">
              {visible.map((t) => (
                <TournamentCard key={t.id} tournament={t} />
              ))}
            </div>

            {visible.length === 0 && (
              <Notice title="Aucun tournoi ne correspond">Essaie un autre mot-clé ou une autre catégorie.</Notice>
            )}
          </>
        )}
      </section>
    </>
  )
}
