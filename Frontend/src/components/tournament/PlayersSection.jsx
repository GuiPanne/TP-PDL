import { useTournamentPlayers } from '../../hooks/useTournamentPlayers'
import SectionTitle from '../ui/SectionTitle'

// Couleurs des pastilles à initiales, utilisées à tour de rôle.
const AVATARS = [
  'bg-rouge text-white',
  'bg-encre text-white',
  'bg-or text-encre',
  'bg-rose-pale text-bordeaux',
]

const initials = (name) => name.replace(/[^A-Za-z]/g, '').slice(0, 2).toUpperCase()

/** Joueurs inscrits (lus via l'API). `isRegistered` ajoute « Toi » en tête de liste, en vert. */
export default function PlayersSection({ tournament: t, isRegistered }) {
  const { data, loading, error } = useTournamentPlayers(t.id)

  const players = (data ?? []).map((player, i) => ({
    name: player.pseudo,
    rank: `Inscrit n° ${player.seed ?? i + 1}`,
    avatar: AVATARS[i % AVATARS.length],
    card: 'bg-white border-encre',
  }))
  const total = players.length + (isRegistered ? 1 : 0)

  const shown = players.slice(0, isRegistered ? 11 : 12)
  const visible = isRegistered
    ? [
        {
          name: 'Toi',
          rank: `Inscrit n° ${total}`,
          avatar: 'bg-sarcelle text-white',
          card: 'bg-sarcelle-pale border-sarcelle',
        },
        ...shown,
      ]
    : shown

  const others = total - visible.length

  return (
    <section id="inscrits" aria-labelledby="h-inscrits" className="flex flex-col gap-[22px]">
      <SectionTitle
        number="02"
        id="h-inscrits"
        aside={
          <span className="disp cut-m bg-encre px-[22px] py-[9px] text-2xl font-black text-white">
            {data ? `${total} / ${t.capacity} inscrits` : `${t.capacity} places`}
          </span>
        }
      >
        Inscrits
      </SectionTitle>

      {loading && !data && (
        <p role="status" className="border-2 border-dashed border-encre bg-white px-6 py-8 text-center font-semibold text-gris-texte">
          Chargement des inscrits…
        </p>
      )}
      {error && (
        <p role="alert" className="border-2 border-dashed border-encre bg-white px-6 py-8 text-center font-semibold text-gris-texte">
          La liste des inscrits est indisponible. {error.message}
        </p>
      )}
      {data && visible.length === 0 && (
        <p className="border-2 border-dashed border-encre bg-white px-6 py-8 text-center font-semibold text-gris-texte">
          Aucun inscrit pour l'instant.
        </p>
      )}

      {visible.length > 0 && (
        <div className="grid grid-cols-[repeat(auto-fit,minmax(min(200px,100%),1fr))] gap-3.5 pr-1.5">
          {visible.map((p) => (
            <div
              key={p.name}
              className={`flex items-center gap-3.5 border-2 px-3.5 py-3 transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px] hover:shadow-[6px_6px_0_var(--color-rouge)] ${p.card}`}
            >
              <span
                className={`disp cut-s inline-flex size-12 flex-none items-center justify-center text-2xl font-black ${p.avatar}`}
              >
                {initials(p.name)}
              </span>
              <div className="flex min-w-0 flex-col">
                <strong className="truncate text-base font-extrabold">{p.name}</strong>
                <span className="text-[13px] font-bold text-gris-doux">{p.rank}</span>
              </div>
            </div>
          ))}
          {others > 0 && (
            <div className="disp flex min-h-[76px] items-center justify-center border-2 border-dashed border-encre px-3.5 py-3 text-[28px] font-black">
              + {others} autres
            </div>
          )}
        </div>
      )}
    </section>
  )
}
