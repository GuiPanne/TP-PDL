import { useState } from 'react'
import Button from '../../ui/Button'
import Dialog from '../../ui/Dialog'
import ToggleCard from '../../ui/ToggleCard'

/** Choix du vainqueur d'un match par l'administrateur. À monter avec `key={match.id}` pour repartir de zéro. */
export default function ResultDialog({ match, pending, error, onClose, onConfirm }) {
  const [winnerId, setWinnerId] = useState(null)

  return (
    <Dialog title="Qui a gagné ?" onClose={onClose}>
      <p className="text-sm font-semibold text-gris-texte">
        {match.code} · Le résultat est enregistré dès la validation, le tableau avance tout seul.
      </p>

      <fieldset className="m-0 flex min-w-0 flex-col gap-3 border-0 p-0">
        <legend className="sr-only">Vainqueur du match</legend>
        {match.slots.map((slot) => (
          <ToggleCard
            key={slot.slot}
            type="radio"
            name="vainqueur"
            title={slot.pseudo}
            text="Désigner comme vainqueur"
            checked={winnerId === slot.userId}
            onChange={() => setWinnerId(slot.userId)}
          />
        ))}
      </fieldset>

      {error && (
        <p role="alert" className="text-sm font-bold text-rouge-profond">
          {error}
        </p>
      )}

      <div className="flex flex-wrap gap-3">
        <Button
          type="button"
          disabled={winnerId === null || pending}
          onClick={() => onConfirm(match.id, winnerId)}
          className="h-[54px] px-6 text-2xl disabled:cursor-not-allowed disabled:opacity-50"
        >
          {pending ? 'Enregistrement…' : 'Valider le vainqueur'}
        </Button>
        <Button type="button" variant="soft" onClick={onClose} className="h-[54px] px-6 text-2xl">
          Annuler
        </Button>
      </div>
    </Dialog>
  )
}
