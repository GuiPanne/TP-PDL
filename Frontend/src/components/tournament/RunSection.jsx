import { useState } from 'react'
import Button from '../ui/Button'
import Dialog from '../ui/Dialog'
import Icon from '../ui/Icon'
import ProgressBar from '../ui/ProgressBar'
import SectionTitle from '../ui/SectionTitle'
import Tag from '../ui/Tag'
import BracketView from './run/BracketView'
import GroupsView from './run/GroupsView'
import ResultDialog from './run/ResultDialog'

function Notice({ children, role }) {
  return (
    <div role={role} className="border-2 border-dashed border-encre bg-white px-6 py-10 text-center text-base font-semibold text-gris-texte">
      {children}
    </div>
  )
}

function Champion({ champion }) {
  return (
    <div role="status" className="cut-l flex animate-pop flex-wrap items-center gap-5 bg-sarcelle px-8 py-6 text-white">
      <Tag tone="or" className="px-4 py-1.5 text-xl">Vainqueur</Tag>
      <strong className="disp text-5xl leading-none font-black break-words">{champion.pseudo}</strong>
    </div>
  )
}

/**
 * Déroulé du tournoi : poules, tableau et loser bracket, tels que le backend les renvoie.
 * L'administrateur peut lancer le tournoi puis cliquer sur un match prêt pour désigner son vainqueur.
 */
export default function RunSection({ run, isAdmin }) {
  const { view, loadState, error, pending, actionError, clearActionError, start, setWinner } = run
  const [selectedId, setSelectedId] = useState(null)
  const [confirmingStart, setConfirmingStart] = useState(false)

  const selected = selectedId === null ? null : (view?.matchesById.get(selectedId) ?? null)
  const canPick = isAdmin && view?.started && !view.finished

  const closeDialogs = () => {
    setSelectedId(null)
    setConfirmingStart(false)
    clearActionError()
  }
  const handleConfirmResult = async (matchId, winnerUserId) => {
    if (await setWinner(matchId, winnerUserId)) closeDialogs()
  }
  const handleStart = async () => {
    if (await start()) closeDialogs()
  }

  let aside = null
  if (view) {
    const label = view.finished ? 'Terminé' : view.started ? 'En cours' : 'Pas commencé'
    aside = <Tag tone={view.started && !view.finished ? 'rouge' : 'or'} className="px-[18px] py-2 text-[19px]">{label}</Tag>
  }

  return (
    <section id="deroule" aria-labelledby="h-deroule" className="flex flex-col gap-[22px]">
      <SectionTitle number="04" id="h-deroule" aside={aside}>Déroulé</SectionTitle>

      {loadState === 'loading' && <Notice role="status">Chargement du déroulé…</Notice>}
      {loadState === 'error' && <Notice role="alert">{error}</Notice>}

      {loadState === 'ready' && !view.started && (
        <div className="flex flex-col items-start gap-4 border-2 border-encre bg-white p-8">
          <p className="max-w-[560px] text-lg leading-[1.65] font-medium text-gris-texte">
            Le tournoi n'a pas encore commencé. Les poules et le tableau apparaîtront ici dès son lancement.
          </p>
          {isAdmin && (
            <Button type="button" onClick={() => { clearActionError(); setConfirmingStart(true) }} className="h-[60px] px-8 text-[26px] font-black">
              Lancer le tournoi
              <Icon name="arrowRight" size={24} strokeWidth={3} />
            </Button>
          )}
        </div>
      )}

      {loadState === 'ready' && view.started && (
        <div className="flex flex-col gap-10">
          {view.finished && view.champion && <Champion champion={view.champion} />}

          <div className="flex flex-col gap-2.5">
            <strong className="text-[15px] font-extrabold">
              {view.progress.played} / {view.progress.total} matchs joués
            </strong>
            <ProgressBar
              percent={view.progress.total === 0 ? 0 : Math.round((view.progress.played / view.progress.total) * 100)}
              className="h-3"
            />
            {canPick && (
              <p className="text-sm font-semibold text-gris-texte">
                Administrateur : clique sur un match « À jouer » pour désigner son vainqueur.
              </p>
            )}
          </div>

          {view.groups.length > 0 && <GroupsView groups={view.groups} onSelect={canPick ? setSelectedId : undefined} />}
          {view.winners.length > 0 && (
            <BracketView
              title={view.losers.length > 0 ? 'Tableau gagnant' : 'Tableau'}
              columns={view.winners}
              onSelect={canPick ? setSelectedId : undefined}
            />
          )}
          {view.losers.length > 0 && (
            <BracketView title="Loser bracket" columns={view.losers} onSelect={canPick ? setSelectedId : undefined} />
          )}
        </div>
      )}

      {selected && selected.state === 'ready' && (
        <ResultDialog
          key={selected.id}
          match={selected}
          pending={pending}
          error={actionError}
          onClose={closeDialogs}
          onConfirm={handleConfirmResult}
        />
      )}

      {confirmingStart && (
        <Dialog title="Lancer le tournoi ?" onClose={closeDialogs}>
          <p className="text-base leading-normal font-semibold text-gris-texte">
            Les inscriptions seront closes et le serveur génère les matchs. Cette action est définitive.
          </p>
          {actionError && (
            <p role="alert" className="text-sm font-bold text-rouge-profond">
              {actionError}
            </p>
          )}
          <div className="flex flex-wrap gap-3">
            <Button type="button" onClick={handleStart} disabled={pending} className="h-[54px] px-6 text-2xl disabled:cursor-not-allowed disabled:opacity-50">
              {pending ? 'Lancement…' : 'Lancer maintenant'}
            </Button>
            <Button type="button" variant="soft" onClick={closeDialogs} className="h-[54px] px-6 text-2xl">
              Annuler
            </Button>
          </div>
        </Dialog>
      )}
    </section>
  )
}
