import {
  DESCRIPTION_MAX,
  MAX_PLAYERS,
  MIN_PLAYERS,
  NAME_MAX,
  PLAYER_PRESETS,
  getPlayersPerGroup,
} from '../../lib/tournamentForm'
import { cx } from '../../lib/cx'
import Field from '../ui/Field'
import BracketNotice from './BracketNotice'
import SectionTitle from '../ui/SectionTitle'
import ToggleCard from '../ui/ToggleCard'

/**
 * Les trois blocs du formulaire. L'état vit dans la page : ici on affiche
 * les valeurs, on remonte les changements, et on montre les erreurs voulues.
 * `games` : la liste des jeux chargée par useGames ({ data, loading, error }).
 */
export default function TournamentForm({ id, values, errors, games, onChange, onBlur, onSubmit }) {
  const text = (name) => ({
    name,
    value: values[name],
    onChange: (e) => onChange(name, e.target.value),
    onBlur: () => onBlur(name),
    error: errors[name],
  })

  const playersPerGroup = getPlayersPerGroup(values)
  const gameOptions = games.data ?? []
  const gameHint = games.loading
    ? 'Chargement de la liste des jeux…'
    : games.error
      ? 'La liste des jeux est indisponible, réessaie plus tard.'
      : undefined

  return (
    <form id={id} noValidate onSubmit={onSubmit} className="flex min-w-0 flex-[999_1_600px] flex-col gap-[56px]">
      <section aria-labelledby="titre-infos" className="flex flex-col gap-6">
        <SectionTitle number="01" id="titre-infos">Informations</SectionTitle>

        <Field
          id="nom"
          label="Nom du tournoi"
          placeholder="Coupe d'hiver 1v1"
          maxLength={NAME_MAX}
          counter={`${values.name.length}/${NAME_MAX}`}
          autoComplete="off"
          required
          {...text('name')}
        />
        <Field
          id="jeu"
          label="Jeu"
          as="select"
          required
          disabled={games.loading || Boolean(games.error)}
          hint={gameHint}
          className="cursor-pointer disabled:cursor-not-allowed"
          {...text('gameId')}
        >
          <option value="">Choisis un jeu</option>
          {gameOptions.map((game) => (
            <option key={game.id} value={String(game.id)}>{game.name}</option>
          ))}
        </Field>
        <Field
          id="description"
          label="Description"
          as="textarea"
          placeholder="Quelques mots pour donner envie de s'inscrire…"
          maxLength={DESCRIPTION_MAX}
          counter={`${values.description.length}/${DESCRIPTION_MAX}`}
          hint="Facultatif."
          {...text('description')}
        />
      </section>

      <section aria-labelledby="titre-dates" className="flex flex-col gap-6">
        <SectionTitle number="02" id="titre-dates">Dates</SectionTitle>

        <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-6">
          <Field id="date-debut" label="Début" type="datetime-local" required {...text('startsAt')} />
          <Field
            id="date-fin"
            label="Fin"
            type="datetime-local"
            hint="Facultatif, tu pourras la préciser plus tard."
            {...text('endsAt')}
          />
        </div>
      </section>

      <section aria-labelledby="titre-format" className="flex flex-col gap-6">
        <SectionTitle number="03" id="titre-format">Format</SectionTitle>

        <div className="flex flex-col gap-3.5">
          <Field
            id="joueurs"
            label="Nombre de joueurs"
            type="number"
            inputMode="numeric"
            min={MIN_PLAYERS}
            max={MAX_PLAYERS}
            required
            {...text('playerCount')}
          />
          <div role="group" aria-label="Nombres de joueurs courants" className="flex flex-wrap gap-2.5">
            {PLAYER_PRESETS.map((n) => {
              const active = Number(values.playerCount) === n
              return (
                <button
                  key={n}
                  type="button"
                  aria-pressed={active}
                  onClick={() => onChange('playerCount', String(n))}
                  className={cx(
                    'disp cut-s h-11 cursor-pointer border-0 px-5 text-xl font-extrabold transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5',
                    active ? 'bg-rouge text-white' : 'bg-sable text-encre',
                  )}
                >
                  {n}
                </button>
              )
            })}
          </div>
        </div>

        <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-5 pr-1.5">
          <ToggleCard
            title="Phase de poules"
            text="Les joueurs s'affrontent d'abord en poules, les meilleurs se qualifient."
            checked={values.hasGroups}
            onChange={(e) => onChange('hasGroups', e.target.checked)}
          />
          <ToggleCard
            title="Loser bracket"
            text="Une seconde chance : les battus continuent dans un tableau des perdants."
            checked={values.hasLosersBracket}
            onChange={(e) => onChange('hasLosersBracket', e.target.checked)}
          />
        </div>

        {values.hasGroups && (
          <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-6">
            <Field
              id="poules"
              label="Nombre de poules"
              type="number"
              inputMode="numeric"
              min={1}
              required
              hint={playersPerGroup && `Environ ${playersPerGroup} joueurs par poule.`}
              {...text('groupCount')}
            />
            <Field
              id="qualifies"
              label="Qualifiés par poule"
              type="number"
              inputMode="numeric"
              min={1}
              required
              {...text('qualifiedPerGroup')}
            />
          </div>
        )}

        <BracketNotice values={values} />
      </section>

      <section aria-labelledby="titre-visibilite" className="flex flex-col gap-6">
        <SectionTitle number="04" id="titre-visibilite">Visibilité</SectionTitle>

        <div role="radiogroup" aria-label="Visibilité du tournoi" className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-5 pr-1.5">
          <ToggleCard
            type="radio"
            name="visibilite"
            title="Public"
            text="Le tournoi apparaît dans la liste : tout le monde peut le consulter et s'y inscrire."
            checked={values.isPublic}
            onChange={() => onChange('isPublic', true)}
          />
          <ToggleCard
            type="radio"
            name="visibilite"
            title="Privé"
            text="Le tournoi n'apparaît pas dans la liste : seuls toi et les administrateurs le voient."
            checked={!values.isPublic}
            onChange={() => onChange('isPublic', false)}
          />
        </div>
      </section>
    </form>
  )
}
