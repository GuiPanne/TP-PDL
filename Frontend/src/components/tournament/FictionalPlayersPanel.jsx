import { useState } from 'react'
import { PSEUDO_MAX } from '../../lib/authForm'
import { addFictionalPlayers, getFictionalSuggestions } from '../../services/tournamentService'
import Button from '../ui/Button'
import Icon from '../ui/Icon'

const INPUT_CLASS =
  'h-11 min-w-0 flex-1 rounded-none border-2 border-encre bg-white px-3 text-[15px] font-semibold text-encre outline-0 transition focus:border-rouge aria-invalid:border-rouge'
const SMALL_BUTTON =
  'disp cut-s inline-flex h-11 w-11 flex-none cursor-pointer items-center justify-center border-0 bg-sable text-lg font-black text-encre transition hover:bg-sable-fonce disabled:cursor-not-allowed disabled:opacity-40'

// Pseudos tirés d'avance pour le bouton ↻ et « Une ligne », sans rappeler le serveur à chaque clic.
const SPARE_SUGGESTIONS = 10

/** Lit les erreurs « Pseudos[i] » renvoyées par l'API : { index: message }, plus un message général éventuel. */
function readErrors(error) {
  const byIndex = {}
  let general = null
  for (const [key, messages] of Object.entries(error.fieldErrors ?? {})) {
    const match = key.match(/^Pseudos\[(\d+)\]$/i)
    if (match) byIndex[Number(match[1])] = messages[0]
    else general ??= messages[0]
  }
  if (Object.keys(byIndex).length === 0) general ??= error.message
  return { byIndex, general }
}

const lower = (names) => new Set(names.map((name) => name.trim().toLowerCase()))

/**
 * Démonstration (administrateur) : remplit les places libres avec des joueurs fictifs.
 * Les pseudos sont proposés par le serveur, libres sur tout le site, et modifiables avant l'ajout.
 * `onAdded` est appelé une fois les joueurs inscrits.
 */
export default function FictionalPlayersPanel({ tournamentId, freePlaces, onAdded }) {
  const [draft, setDraft] = useState(null)
  const [spare, setSpare] = useState([])
  const [errors, setErrors] = useState({})
  const [generalError, setGeneralError] = useState(null)
  const [notice, setNotice] = useState(null)
  const [pending, setPending] = useState(false)

  /** `count` pseudos libres qui ne sont pas déjà dans `rows`, pris dans la réserve puis demandés au serveur. */
  const takeNames = async (count, rows, pool = spare) => {
    const used = lower(rows)
    let available = pool.filter((name) => !used.has(name.toLowerCase()))
    if (available.length < count) {
      const fresh = await getFictionalSuggestions(count + rows.length + SPARE_SUGGESTIONS)
      available = fresh.filter((name) => !used.has(name.toLowerCase()))
    }
    setSpare(available.slice(count))
    return available.slice(0, count)
  }

  const run = async (action) => {
    setPending(true)
    setGeneralError(null)
    try {
      await action()
    } catch (error) {
      setGeneralError(error.message)
    } finally {
      setPending(false)
    }
  }

  const open = () =>
    run(async () => {
      setErrors({})
      setNotice(null)
      setDraft(await takeNames(freePlaces, [], []))
    })
  const close = () => setDraft(null)

  const update = (index, value) => {
    setDraft((rows) => rows.map((row, i) => (i === index ? value : row)))
    setErrors((current) => ({ ...current, [index]: undefined }))
  }
  const regenerate = (index) =>
    run(async () => {
      const [name] = await takeNames(1, draft)
      update(index, name)
    })
  const removeRow = (index) => {
    setDraft((rows) => rows.filter((_, i) => i !== index))
    setErrors({})
  }
  const addRow = () =>
    run(async () => {
      const [name] = await takeNames(1, draft)
      setDraft((rows) => [...rows, name])
    })

  const submit = async () => {
    setPending(true)
    setGeneralError(null)
    setNotice(null)
    let rows = draft.map((pseudo) => pseudo.trim())
    try {
      for (let attempt = 0; ; attempt++) {
        try {
          await addFictionalPlayers(tournamentId, rows)
          setDraft(null)
          onAdded()
          return
        } catch (error) {
          const { byIndex, general } = readErrors(error)
          const taken = Object.keys(byIndex).map(Number)
          // Pseudos pris entre-temps (409) : on les remplace d'office et on réessaie une fois.
          if (error.status !== 409 || taken.length === 0 || general || attempt > 0) {
            setErrors(byIndex)
            setGeneralError(
              Object.keys(byIndex).length > 0
                ? "Aucun joueur n'a été ajouté : corrige les lignes en rouge."
                : `Aucun joueur n'a été ajouté. ${general}`,
            )
            setDraft(rows)
            return
          }
          const replacements = await takeNames(taken.length, rows)
          const renamed = taken.map((index, i) => `${rows[index]} → ${replacements[i]}`)
          rows = rows.map((pseudo, index) => (taken.includes(index) ? replacements[taken.indexOf(index)] : pseudo))
          setNotice(`Déjà pris, remplacé${taken.length > 1 ? 's' : ''} : ${renamed.join(', ')}.`)
        }
      }
    } catch (error) {
      setGeneralError(`Aucun joueur n'a été ajouté. ${error.message}`)
    } finally {
      setPending(false)
    }
  }

  const freeLabel =
    freePlaces === 0
      ? 'Le tournoi est complet : tu peux le lancer.'
      : freePlaces === 1
        ? '1 place libre. Remplis-la avec un joueur fictif pour montrer le déroulé.'
        : `${freePlaces} places libres. Remplis-les avec des joueurs fictifs pour montrer le déroulé.`

  return (
    <div className="flex flex-col gap-4 border-2 border-dashed border-encre bg-white p-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-col gap-1">
          <strong className="disp text-2xl font-black">Joueurs fictifs</strong>
          <span className="text-sm font-semibold text-gris-texte">{freeLabel}</span>
        </div>
        {!draft && freePlaces > 0 && (
          <Button type="button" onClick={open} disabled={pending} className="h-[50px] px-5 text-xl disabled:opacity-50">
            {pending ? 'Préparation…' : 'Remplir les places'}
          </Button>
        )}
      </div>

      {notice && (
        <p role="status" className="text-sm font-bold text-sarcelle-fonce">
          {notice}
        </p>
      )}

      {draft && (
        <div className="flex flex-col gap-3">
          <ol className="m-0 flex list-none flex-col gap-2 p-0">
            {draft.map((pseudo, index) => (
              <li key={index} className="flex flex-col gap-1">
                <div className="flex items-center gap-2">
                  <span className="w-7 flex-none text-right text-sm font-extrabold text-gris-doux">{index + 1}</span>
                  <label htmlFor={`fictif-${index}`} className="sr-only">
                    Pseudo du joueur fictif {index + 1}
                  </label>
                  <input
                    id={`fictif-${index}`}
                    value={pseudo}
                    maxLength={PSEUDO_MAX}
                    onChange={(e) => update(index, e.target.value)}
                    aria-invalid={errors[index] ? true : undefined}
                    aria-describedby={errors[index] ? `fictif-${index}-erreur` : undefined}
                    className={INPUT_CLASS}
                  />
                  <button
                    type="button"
                    onClick={() => regenerate(index)}
                    disabled={pending}
                    title="Tirer un autre nom"
                    aria-label={`Tirer un autre nom pour le joueur ${index + 1}`}
                    className={SMALL_BUTTON}
                  >
                    ↻
                  </button>
                  <button
                    type="button"
                    onClick={() => removeRow(index)}
                    disabled={draft.length === 1 || pending}
                    title="Retirer cette ligne"
                    aria-label={`Retirer le joueur ${index + 1}`}
                    className={SMALL_BUTTON}
                  >
                    ×
                  </button>
                </div>
                {errors[index] && (
                  <p id={`fictif-${index}-erreur`} className="pl-9 text-sm font-bold text-rouge-profond">
                    {errors[index]}
                  </p>
                )}
              </li>
            ))}
          </ol>

          {generalError && (
            <p role="alert" className="border-2 border-rouge px-4 py-3 text-sm font-bold text-rouge-profond">
              {generalError}
            </p>
          )}

          <div className="flex flex-wrap items-center gap-3">
            <Button type="button" onClick={submit} disabled={pending} className="h-[50px] px-5 text-xl disabled:cursor-not-allowed disabled:opacity-50">
              {pending ? 'Ajout…' : `Ajouter ${draft.length} joueur${draft.length > 1 ? 's' : ''}`}
            </Button>
            {draft.length < freePlaces && (
              <Button type="button" variant="soft" onClick={addRow} disabled={pending} className="h-[50px] px-5 text-xl">
                <Icon name="plus" size={20} strokeWidth={3} /> Une ligne
              </Button>
            )}
            <Button type="button" variant="soft" onClick={close} disabled={pending} className="h-[50px] px-5 text-xl">
              Annuler
            </Button>
          </div>
        </div>
      )}

      {!draft && generalError && (
        <p role="alert" className="text-sm font-bold text-rouge-profond">
          {generalError}
        </p>
      )}
    </div>
  )
}
