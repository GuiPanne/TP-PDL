import { useMemo, useState } from 'react'
import FeaturedTournament from '../components/tournaments/FeaturedTournament'
import Ticker from '../components/tournaments/Ticker'
import TournamentCard from '../components/tournaments/TournamentCard'
import TournamentFilters from '../components/tournaments/TournamentFilters'
import Tag from '../components/ui/Tag'
import { getFeaturedTournament, getListedTournaments, matchesSearch } from '../lib/tournaments'

const featured = getFeaturedTournament()
const allTournaments = getListedTournaments()

export default function TournamentsPage() {
  const [query, setQuery] = useState('')
  const [category, setCategory] = useState('Toutes')

  const visible = useMemo(
    () =>
      allTournaments.filter(
        (t) => (category === 'Toutes' || t.category === category) && matchesSearch(t, query),
      ),
    [category, query],
  )

  return (
    <>
      <Ticker />
      <FeaturedTournament tournament={featured} />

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
            {visible.length} {visible.length > 1 ? 'tournois' : 'tournoi'}
          </span>
        </div>

        <TournamentFilters
          query={query}
          onQueryChange={setQuery}
          category={category}
          onCategoryChange={setCategory}
        />

        <div className="mt-2.5 grid grid-cols-[repeat(auto-fit,minmax(min(340px,100%),1fr))] gap-x-[30px] gap-y-[34px] pr-2">
          {visible.map((t) => (
            <TournamentCard key={t.id} tournament={t} />
          ))}
        </div>

        {visible.length === 0 && (
          <div className="flex flex-col items-center gap-2 border-2 border-dashed border-encre bg-white px-6 py-14 text-center">
            <h3 className="disp text-[40px] font-black">Aucun tournoi ne correspond</h3>
            <p className="text-base font-semibold text-gris-texte">Essaie un autre mot-clé ou une autre catégorie.</p>
          </div>
        )}
      </section>
    </>
  )
}