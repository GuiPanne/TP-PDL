import { cx } from '../../lib/cx'
import { STATUS } from '../../lib/status'
import Icon from '../ui/Icon'

const STATUS_OPTIONS = ['open', 'finished', 'running']

/** Valeur du filtre de jeu quand aucun jeu n'est choisi. */
export const ALL_GAMES = 'Tous les jeux'

export default function TournamentFilters({
  query,
  onQueryChange,
  startDate,
  onStartDateChange,
  status,
  onStatusChange,
  games: available,
  game,
  onGameChange,
}) {
  const games = [ALL_GAMES, ...available]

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
        <div className="flex h-[58px] max-w-full items-center gap-3 border-2 border-encre bg-white px-4 text-[15px] font-extrabold text-encre">
          <label htmlFor="f-date">Date de début</label>
          <input
            id="f-date"
            type="date"
            value={startDate}
            onChange={(e) => onStartDateChange(e.target.value)}
            className="min-w-0 cursor-pointer"
          />
          {startDate && (
            <button
              type="button"
              onClick={() => onStartDateChange('')}
              aria-label="Effacer la date"
              className="cursor-pointer text-rouge-profond underline"
            >
              Effacer
            </button>
          )}
        </div>
        <div className="relative flex-none">
          <label htmlFor="f-statut" className="sr-only">Statut</label>
          <select
            id="f-statut"
            value={status}
            onChange={(e) => onStatusChange(e.target.value)}
            className="h-[58px] cursor-pointer appearance-none rounded-none border-2 border-encre bg-white pr-12 pl-5 text-[15px] font-extrabold text-encre"
          >
            <option value="">Tous les statuts</option>
            {STATUS_OPTIONS.map((value) => (
              <option key={value} value={value}>{STATUS[value].label}</option>
            ))}
          </select>
          <Icon name="chevronDown" size={18} strokeWidth={3} className="pointer-events-none absolute top-5 right-4" />
        </div>
      </div>

      {available.length > 0 && (
        <div role="group" aria-label="Jeux" className="flex flex-wrap gap-2.5">
          {games.map((label) => {
            const active = game === label
            return (
              <button
                key={label}
                type="button"
                aria-pressed={active}
                onClick={() => onGameChange(label)}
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
