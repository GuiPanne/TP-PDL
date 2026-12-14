import { useState } from 'react'
import { Link } from 'react-router-dom'
import HistoryItem from '../components/profile/HistoryItem'
import HistoryStats from '../components/profile/HistoryStats'
import Button from '../components/ui/Button'
import { useUserHistory } from '../hooks/useUserHistory'
import { cx } from '../lib/cx'
import { HISTORY_FILTERS, filterHistory, getHistoryStats } from '../lib/history'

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

/** Historique des tournois de l'utilisateur connecté (page protégée par RequireAuth). */
export default function HistoryPage() {
  const { history, isLoading, error, reload } = useUserHistory()
  const [filter, setFilter] = useState('all')

  if (isLoading) {
    return (
      <div className={WRAPPER}>
        <Message title="Chargement…" role="status" />
      </div>
    )
  }

  if (error) {
    return (
      <div className={WRAPPER}>
        <Message title="Oups" text={error} role="alert">
          <Button type="button" onClick={reload} className="h-[54px] px-6 text-2xl">
            Réessayer
          </Button>
        </Message>
      </div>
    )
  }

  if (history.length === 0) {
    return (
      <div className={WRAPPER}>
        <Message title="Aucun tournoi pour le moment" text="Inscris-toi à un tournoi pour le retrouver ici.">
          <Button as={Link} to="/" className="h-[54px] px-6 text-2xl">
            Voir les tournois
          </Button>
        </Message>
      </div>
    )
  }

  const visible = filterHistory(history, filter)

  return (
    <div className={WRAPPER}>
      <HistoryStats stats={getHistoryStats(history)} />

      <section aria-labelledby="titre-historique" className="flex flex-col gap-6">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <h2 id="titre-historique" className="disp text-[clamp(40px,5vw,60px)] leading-[0.95] font-black">
            Mes tournois
          </h2>

          <div role="group" aria-label="Filtrer par état" className="flex flex-wrap gap-2.5">
            {HISTORY_FILTERS.map((option) => {
              const active = filter === option.value
              return (
                <button
                  key={option.value}
                  type="button"
                  aria-pressed={active}
                  onClick={() => setFilter(option.value)}
                  className={cx(
                    'disp cut-s h-11 cursor-pointer border-0 px-5 text-xl font-extrabold transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5',
                    active ? 'bg-rouge text-white' : 'bg-sable text-encre',
                  )}
                >
                  {option.label}
                </button>
              )
            })}
          </div>
        </div>

        {visible.length > 0 ? (
          <ul className="m-0 flex list-none flex-col gap-3.5 p-0 pr-1.5">
            {visible.map((entry) => (
              <HistoryItem key={entry.id} entry={entry} />
            ))}
          </ul>
        ) : (
          <Message title="Aucun tournoi ici" text="Aucun de tes tournois ne correspond à ce filtre." />
        )}
      </section>
    </div>
  )
}