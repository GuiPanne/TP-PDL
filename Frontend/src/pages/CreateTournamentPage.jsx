import { useState } from 'react'
import { Link } from 'react-router-dom'
import CreatedBanner from '../components/creation/CreatedBanner'
import SummaryPanel from '../components/creation/SummaryPanel'
import TournamentForm from '../components/creation/TournamentForm'
import Icon from '../components/ui/Icon'
import SpeedLines from '../components/ui/SpeedLines'
import Tag from '../components/ui/Tag'
import { useCreateTournament } from '../hooks/useCreateTournament'
import { useGames } from '../hooks/useGames'
import { INITIAL_VALUES, toPayload, validate } from '../lib/tournamentForm'

const FORM_ID = 'formulaire-tournoi'

// Identifiant des champs, dans l'ordre de la page (pour mettre le focus sur le premier en erreur).
const FIELD_IDS = {
  name: 'nom',
  gameId: 'jeu',
  startsAt: 'date-debut',
  endsAt: 'date-fin',
  playerCount: 'joueurs',
  groupCount: 'poules',
  qualifiedPerGroup: 'qualifies',
}

/** Page réservée aux utilisateurs connectés (voir RequireAuth). */
export default function CreateTournamentPage() {
  const [values, setValues] = useState(INITIAL_VALUES)
  const [touched, setTouched] = useState({})
  const [submitted, setSubmitted] = useState(false)
  const { created, create, reset, pending, error } = useCreateTournament()
  const games = useGames()

  const errors = validate(values)
  const visibleErrors = Object.fromEntries(
    Object.entries(errors).filter(([field]) => submitted || touched[field]),
  )

  const handleChange = (field, value) => setValues((prev) => ({ ...prev, [field]: value }))
  const handleBlur = (field) => setTouched((prev) => ({ ...prev, [field]: true }))

  const handleSubmit = (e) => {
    e.preventDefault()
    if (pending) return
    setSubmitted(true)

    const firstInvalid = Object.keys(FIELD_IDS).find((field) => errors[field])
    if (firstInvalid) {
      document.getElementById(FIELD_IDS[firstInvalid])?.focus()
      return
    }
    create(toPayload(values))
  }

  // Messages du serveur (400 de validation : un par champ fautif, sinon le message général).
  const fieldMessages = error ? Object.values(error.fieldErrors).flat() : []
  const problems = fieldMessages.length > 0 ? fieldMessages : error ? [error.message] : []

  const handleCreateAnother = () => {
    setValues(INITIAL_VALUES)
    setTouched({})
    setSubmitted(false)
    reset()
  }

  return (
    <>
      <section
        aria-label="Création d'un tournoi"
        className="mx-auto flex w-full max-w-[1280px] flex-col gap-3.5 px-10"
      >
        <Link
          to="/"
          className="disp inline-flex min-h-11 items-center gap-2 self-start text-xl font-extrabold text-gris-texte transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px]"
        >
          <Icon name="arrowLeft" strokeWidth={3} /> Tous les tournois
        </Link>

        <div className="cut-xl relative flex animate-rise flex-col items-start gap-6 overflow-hidden bg-encre px-14 pt-[52px] pb-[120px] text-white">
          <SpeedLines />
          <Tag tone="verre" className="relative px-4 py-[7px] text-lg">Espace organisateur</Tag>
          <h1 className="disp relative text-[clamp(56px,7.4vw,112px)] leading-[0.85] font-black">
            Créer un <span className="text-rouge-clair">tournoi</span>
          </h1>
          <p className="relative max-w-[520px] text-[19px] leading-[1.55] text-[#f1e8e6]">
            Donne-lui un nom, fixe les dates et choisis le format. Le récapitulatif se met à jour au fur et à mesure.
          </p>
        </div>
      </section>

      {created ? (
        <div className="mx-auto w-full max-w-[1280px] px-10 pt-16">
          <CreatedBanner tournament={created} onCreateAnother={handleCreateAnother} />
        </div>
      ) : (
        <div className="mx-auto flex w-full max-w-[1280px] flex-wrap items-start gap-11 px-10 pt-16">
          {problems.length > 0 && (
            <div role="alert" className="w-full border-2 border-rouge bg-white px-6 py-4 text-base font-bold text-rouge-profond">
              Le tournoi n'a pas pu être créé :
              <ul className="m-0 mt-1 list-disc pl-5 font-semibold">
                {problems.map((message) => (
                  <li key={message}>{message}</li>
                ))}
              </ul>
            </div>
          )}
          <TournamentForm
            id={FORM_ID}
            values={values}
            errors={visibleErrors}
            games={games}
            onChange={handleChange}
            onBlur={handleBlur}
            onSubmit={handleSubmit}
          />
          <SummaryPanel values={values} games={games.data ?? []} formId={FORM_ID} pending={pending} />
        </div>
      )}
    </>
  )
}
