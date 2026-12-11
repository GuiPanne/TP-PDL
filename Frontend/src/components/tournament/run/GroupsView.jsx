import { Link } from 'react-router-dom'
import FictionalBadge from '../../ui/FictionalBadge'
import MatchCard from './MatchCard'
import Tag from '../../ui/Tag'

function Standings({ standings }) {
  return (
    <table className="w-full border-collapse text-left text-sm">
      <thead>
        <tr className="border-b-2 border-encre text-xs font-extrabold tracking-widest text-gris-doux uppercase">
          <th scope="col" className="w-8 py-2">#</th>
          <th scope="col" className="py-2">Joueur</th>
          <th scope="col" className="w-10 py-2 text-right"><abbr title="Matchs joués">J</abbr></th>
          <th scope="col" className="w-10 py-2 text-right"><abbr title="Victoires">V</abbr></th>
        </tr>
      </thead>
      <tbody>
        {standings.map((row, i) => (
          <tr key={row.userId} className={row.qualified ? 'bg-sarcelle-pale' : ''}>
            <td className="py-2 pl-1 font-extrabold">{i + 1}</td>
            <td className="py-2 font-extrabold">
              {row.isFictional ? (
                row.pseudo
              ) : (
                <Link to={`/joueurs/${row.userId}`} title={`Voir le profil de ${row.pseudo}`} className="hover:underline">
                  {row.pseudo}
                </Link>
              )}
              {row.isFictional && <FictionalBadge className="ml-2" />}
              {row.qualified && <span className="ml-2 text-xs font-extrabold text-sarcelle-fonce uppercase">Qualifié</span>}
            </td>
            <td className="py-2 text-right font-bold">{row.played}</td>
            <td className="py-2 pr-1 text-right font-bold">{row.wins}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}

/** Phase de poules : classement et matchs de chaque poule. */
export default function GroupsView({ groups, onSelect }) {
  return (
    <div className="flex flex-col gap-3.5">
      <h3 className="disp text-4xl font-black">Phase de poules</h3>
      <div className="grid grid-cols-[repeat(auto-fit,minmax(min(380px,100%),1fr))] gap-6">
        {groups.map((group) => (
          <section key={group.name} aria-label={group.name} className="flex flex-col gap-4 border-2 border-encre bg-white p-6">
            <Tag tone="encre" className="self-start px-3.5 py-1 text-xl">{group.name}</Tag>
            <Standings standings={group.standings} />
            <div className="grid grid-cols-[repeat(auto-fit,minmax(min(200px,100%),1fr))] gap-3">
              {group.matches.map((match) => (
                <MatchCard key={match.id} match={match} onSelect={onSelect} />
              ))}
            </div>
          </section>
        ))}
      </div>
    </div>
  )
}
