import { NEW_TOURNAMENT_STATUS, formatDateTime, getBracketInfo, getFormatLabel, getVisibilityLabel } from '../../lib/tournamentForm'
import Button from '../ui/Button'
import Icon from '../ui/Icon'
import Tag from '../ui/Tag'

function Row({ icon, label, value }) {
  return (
    <div className="flex items-start gap-3 bg-sable px-4 py-3.5">
      <Icon name={icon} size={22} className="mt-0.5 flex-none" />
      <div className="flex min-w-0 flex-col">
        <span className="text-[13px] font-bold text-gris-doux">{label}</span>
        <span className={value ? 'text-[15px] font-extrabold' : 'text-[15px] font-semibold text-gris-doux'}>
          {value ?? 'À renseigner'}
        </span>
      </div>
    </div>
  )
}

/** Récapitulatif en direct à côté du formulaire, avec le bouton de création. */
export default function SummaryPanel({ values, games = [], formId, pending = false }) {
  const players = Number(values.playerCount)
  const game = games.find((g) => String(g.id) === values.gameId)
  const bracket = getBracketInfo(values)

  return (
    <aside aria-label="Récapitulatif" className="max-w-[430px] min-w-0 flex-[1_1_340px] self-start pr-2.5 lg:sticky lg:top-6">
      <div className="drop-shadow-panneau">
        <div className="cut-l bg-encre p-0.5">
          <div className="cut-l-in flex flex-col gap-[22px] bg-white p-8">
            <Tag tone="rouge" className="self-start px-3.5 py-[5px] text-xl font-black">Récapitulatif</Tag>

            <div className="flex flex-col gap-2">
              <h2
                className={`disp text-[44px] leading-[0.95] font-black break-words ${values.name.trim() ? '' : 'text-gris-doux'}`}
              >
                {values.name.trim() || 'Nom du tournoi'}
              </h2>
              {values.description.trim() && (
                <p className="text-[15px] leading-normal font-semibold text-gris-texte">{values.description.trim()}</p>
              )}
            </div>

            <div className="flex flex-col gap-2.5">
              <Row icon="trophy" label="Jeu" value={game?.name} />
              <Row icon="calendar" label="Début" value={formatDateTime(values.startsAt)} />
              <Row icon="clock" label="Fin" value={formatDateTime(values.endsAt)} />
              <Row
                icon="users"
                label="Joueurs"
                value={Number.isInteger(players) && players > 0 ? `${players} joueurs` : null}
              />
              <Row icon="format" label="Format" value={getFormatLabel(values)} />
              {values.hasGroups && (
                <Row
                  icon="users"
                  label="Poules"
                  value={`${values.groupCount} poules, ${values.qualifiedPerGroup} qualifiés par poule`}
                />
              )}
              <Row icon="user" label="Visibilité" value={getVisibilityLabel(values.isPublic)} />
              {bracket && (
                <Row
                  icon="format"
                  label="Arbre d'élimination"
                  value={`${bracket.bracketSize} places${bracket.byes > 0 ? `, ${bracket.byes} ${bracket.byes > 1 ? 'byes' : 'bye'}` : ''}`}
                />
              )}
            </div>

            <Button
              type="submit"
              form={formId}
              disabled={pending}
              className="h-[66px] text-3xl font-black disabled:cursor-not-allowed disabled:opacity-50"
            >
              {pending ? 'Création…' : 'Créer le tournoi'}
              {!pending && <Icon name="arrowRight" size={26} strokeWidth={3} />}
            </Button>

            <p className="border-t-2 border-sable pt-[18px] text-[13px] leading-normal font-semibold text-gris-doux">
              Le tournoi sera créé avec le statut « {NEW_TOURNAMENT_STATUS} ».
            </p>
          </div>
        </div>
      </div>
    </aside>
  )
}
