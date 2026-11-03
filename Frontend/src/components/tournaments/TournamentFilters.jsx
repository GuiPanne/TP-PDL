import { cx } from '../../lib/cx'
import Icon from '../ui/Icon'

const DATE_OPTIONS = ['Toutes les dates', 'Ce week-end', 'Ce mois-ci']
const STATUS_OPTIONS = ['Tous les statuts', 'Ouvert', 'Bientôt complet', 'Complet']

function Select({ id, label, options }) {
  return (
    <div className="relative flex-none">
      <label htmlFor={id} className="sr-only">
        {label}
      </label>
      {/* Visuel uniquement pour l'instant (comme sur la maquette) : pas encore branché. */}
      <select
        id={id}
        className="h-[58px] cursor-pointer appearance-none rounded-none border-2 border-encre bg-white pr-12 pl-5 text-[15px] font-extrabold text-encre"
      >
        {options.map((o) => (
          <option key={o}>{o}</option>
        ))}
      </select>
      <Icon name="chevronDown" size={18} strokeWidth={3} className="pointer-events-none absolute top-5 right-4" />
    </div>
  )
}

/** Recherche, listes déroulantes et pastilles de catégories (celles des tournois affichés, s'il y en a). */
export default function TournamentFilters({ query, onQueryChange, categories: available, category, onCategoryChange }) {
  const categories = ['Toutes', ...available]

  return (
    <>
      <div className="flex flex-wrap gap-3">
        <div className="flex h-[58px] min-w-0 flex-[1_1_320px] items-center gap-3 border-2 border-encre bg-white px-5 transition focus-within:border-rouge focus-within:shadow-[5px_5px_0_var(--color-rouge)]">
          <Icon name="search" size={22} strokeWidth={2.6} />
          <label htmlFor="recherche" className="sr-only">
            Rechercher un tournoi
          </label>
          <input
            id="recherche"
            type="search"
            value={query}
            onChange={(e) => onQueryChange(e.target.value)}
            placeholder="Rechercher un tournoi, un jeu, une ville…"
            className="h-full min-w-0 flex-1 border-0 bg-transparent text-base font-semibold text-encre outline-0"
          />
        </div>
        <Select id="f-date" label="Date" options={DATE_OPTIONS} />
        <Select id="f-statut" label="Statut" options={STATUS_OPTIONS} />
      </div>

      {available.length > 0 && (
        <div role="group" aria-label="Catégories" className="flex flex-wrap gap-2.5">
          {categories.map((label) => {
            const active = category === label
            return (
              <button
                key={label}
                type="button"
                aria-pressed={active}
                onClick={() => onCategoryChange(label)}
                className={cx(
                  'disp cut-s h-12 cursor-pointer border-0 px-6 text-[21px] font-extrabold transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5',
                  active ? 'bg-rouge text-white' : 'bg-sable text-encre',
                )}
              >
                {label}
              </button>
            )
          })}
        </div>
      )}
    </>
  )
}
