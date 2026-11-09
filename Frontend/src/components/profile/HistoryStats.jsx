import { formatRank } from '../../lib/history'

/** Quatre chiffres clés, calculés sur les tournois terminés. */
export default function HistoryStats({ stats }) {
  const items = [
    { label: 'Tournois joués', value: stats.played },
    { label: 'Victoires', value: stats.wins },
    { label: 'Podiums', value: stats.podiums },
    { label: 'Meilleur classement', value: stats.bestRank ? formatRank(stats.bestRank) : '—' },
  ]

  return (
    <dl className="m-0 grid grid-cols-[repeat(auto-fit,minmax(min(220px,100%),1fr))] gap-[26px] pr-1.5">
      {items.map((item) => (
        <div key={item.label} className="drop-shadow-fait">
          <div className="cut-l bg-encre p-0.5">
            <div className="cut-l-in flex flex-col gap-1 bg-white px-6 py-5">
              <dt className="text-xs font-extrabold tracking-widest text-gris-doux uppercase">{item.label}</dt>
              <dd className="disp m-0 text-[56px] leading-[0.95] font-black">{item.value}</dd>
            </div>
          </div>
        </div>
      ))}
    </dl>
  )
}