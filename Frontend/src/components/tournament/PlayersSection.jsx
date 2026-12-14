import { useState } from 'react'
import { removeFictionalPlayer } from '../../services/tournamentService'
import FictionalBadge from '../ui/FictionalBadge'
import SectionTitle from '../ui/SectionTitle'
import FictionalPlayersPanel from './FictionalPlayersPanel'

// Couleurs des pastilles à initiales, utilisées à tour de rôle.
const AVATARS = [
  'bg-rouge text-white',
  'bg-encre text-white',
  'bg-or text-encre',
  'bg-rose-pale text-bordeaux',
]

const initials = (name) => name.replace(/[^A-Za-z]/g, '').slice(0, 2).toUpperCase()

/**
 * Joueurs inscrits (`players` : la ressource { data, loading, error, reload } lue par la page).
 * Le compte connecté (`currentUserId`) apparaît en tête de liste, en vert.
 * `canManageFictional` (organisateur, tournoi pas encore lancé) : ajout et retrait de joueurs fictifs.
 */
export default function PlayersSection({ tournament: t, players: resource, currentUserId = null, canManageFictional = false, onRosterChanged }) {
  const { data, loading, error, reload } = resource
  const [removeError, setRemoveError] = useState(null)

  const all = (data ?? []).map((player, i) => {
    const isMe = player.userId === currentUserId
    return {
      key: player.userId,
      userId: player.userId,
      name: isMe ? `${player.pseudo} (toi)` : player.pseudo,
      isFictional: player.isFictional,
      rank: `Inscrit n° ${player.seed ?? i + 1}`,
      avatar: isMe ? 'bg-sarcelle text-white' : AVATARS[i % AVATARS.length],
      card: isMe ? 'bg-sarcelle-pale border-sarcelle' : 'bg-white border-encre',
      isMe,
    }
  })
  // Le compte connecté passe en premier, les autres gardent l'ordre des seeds.
  const players = [...all.filter((p) => p.isMe), ...all.filter((p) => !p.isMe)]
  const total = players.length

  // Les inscrits ont changé : on relit la liste, et la page relit le tournoi (nombre d'inscrits, lancement).
  const rosterChanged = () => {
    reload()
    onRosterChanged?.()
  }

  const removeFictional = async (userId) => {
    setRemoveError(null)
    try {
      await removeFictionalPlayer(t.id, userId)
      rosterChanged()
    } catch (e) {
      setRemoveError(e.message)
    }
  }

  // L'organisateur voit tous les inscrits pour pouvoir retirer n'importe quel joueur fictif.
  const visible = players.slice(0, canManageFictional ? Infinity : 12)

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
      {canManageFictional && data && (
        <FictionalPlayersPanel
          tournamentId={t.id}
          freePlaces={Math.max(t.capacity - data.length, 0)}
          onAdded={rosterChanged}
        />
      )}
      {removeError && (
        <p role="alert" className="text-sm font-bold text-rouge-profond">
          {removeError}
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
              key={p.key}
              className={`flex items-center gap-3.5 border-2 px-3.5 py-3 transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px] hover:shadow-[6px_6px_0_var(--color-rouge)] ${p.card}`}
            >
              <span
                className={`disp cut-s inline-flex size-12 flex-none items-center justify-center text-2xl font-black ${p.avatar}`}
              >
                {initials(p.name.replace(' (toi)', ''))}
              </span>
              <div className="flex min-w-0 flex-1 flex-col">
                <strong className="truncate text-base font-extrabold">{p.name}</strong>
                <span className="flex items-center gap-2 text-[13px] font-bold text-gris-doux">
                  {p.rank}
                  {p.isFictional && <FictionalBadge />}
                </span>
              </div>
              {canManageFictional && p.isFictional && (
                <button
                  type="button"
                  onClick={() => removeFictional(p.userId)}
                  title="Retirer ce joueur fictif"
                  aria-label={`Retirer le joueur fictif ${p.name}`}
                  className="disp cut-s inline-flex size-9 flex-none cursor-pointer items-center justify-center border-0 bg-sable text-lg font-black transition hover:bg-rouge hover:text-white"
                >
                  ×
                </button>
              )}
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
