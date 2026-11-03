import MatchCard from './MatchCard'

/** Un tableau d'élimination : une colonne par tour. */
export default function BracketView({ title, columns, onSelect }) {
  return (
    <div className="flex flex-col gap-3.5">
      <h3 className="disp text-4xl font-black">{title}</h3>
      <div className="overflow-x-auto border-2 border-encre bg-white p-8">
        <div className="flex min-w-max items-stretch gap-12 pr-1">
          {columns.map((column, i) => (
            <div key={column.round} className="flex w-[230px] flex-none flex-col gap-3.5">
              <span className={`disp text-[22px] font-black ${i === columns.length - 1 ? 'text-rouge-profond' : ''}`}>
                {column.title}
              </span>
              <div className="flex flex-1 flex-col justify-around gap-4">
                {column.matches.map((match) => (
                  <MatchCard key={match.id} match={match} onSelect={onSelect} />
                ))}
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  )
}
