import { PLAYER_NAMES } from '../../data/tournaments'
import SectionTitle from '../ui/SectionTitle'

// Couleurs des pastilles à initiales, utilisées à tour de rôle.
const AVATARS = [
  'bg-rouge text-white',
  'bg-encre text-white',
  'bg-or text-encre',
  'bg-rose-pale text-bordeaux',
]

const initials = (name) => name.replace(/[^A-Za-z]/g, '').slice(0, 2).toUpperCase()

/** `isRegistered` ajoute « Toi » en tête de liste, en vert. */
export default function PlayersSection({ tournament: t, isRegistered }) {
  const total = t.registered + (isRegistered ? 1 : 0)
  const names = PLAYER_NAMES.slice(0, Math.min(12, t.registered))

  const players = names.map((name, i) => ({
    name,
    rank: `Inscrit n° ${i + 1}`,
    avatar: AVATARS[i % AVATARS.length],
    card: 'bg-white border-encre',
  }))

  const visible = isRegistered
    ? [
        {
          name: 'Toi',
          rank: `Inscrit n° ${total}`,
          avatar: 'bg-sarcelle text-white',
          card: 'bg-sarcelle-pale border-sarcelle',
        },
        ...players.slice(0, 11),
      ]
    : players

  const others = total - visible.length

  return (
    <section id="inscrits" aria-labelledby="h-inscrits" className="flex flex-col gap-[22px]">
      <SectionTitle
        number="03"
        id="h-inscrits"
        aside={
          <span className="disp cut-m bg-encre px-[22px] py-[9px] text-2xl font-black text-white">
            {total} / {t.capacity} inscrits
          </span>
        }
      >
        Inscrits
      </SectionTitle>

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
    </section>
  )
}