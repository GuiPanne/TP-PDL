import { useState } from 'react'
import { getStatus, isStarted } from '../../lib/tournaments'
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
 * L'organisateur (ou un administrateur) lance le tournoi, génère le tableau après les poules, puis clique sur un match prêt
 * pour désigner son vainqueur.
 */
export default function RunSection({ tournament, run, canManage }) {
  const { view, loadState, error, pending, actionError, clearActionError, start, generateBracket, setWinner } = run
  const [selectedId, setSelectedId] = useState(null)
  const [confirmingStart, setConfirmingStart] = useState(false)

  const started = isStarted(tournament)
  // Le serveur n'accepte de lancer qu'un tournoi complet (nombre d'inscrits inconnu : on laisse le serveur trancher).
  const isFull = tournament.registered === null || tournament.registered >= tournament.capacity
  const status = getStatus(tournament)
  const selected = selectedId === null ? null : (view?.matchesById.get(selectedId) ?? null)
  const canPick = canManage && started && !view?.finished
  const canGenerateBracket = canManage && view?.groupStageDone && view.winners.length === 0 && !view.finished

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

  const label = status === 'finished' ? 'Terminé' : started ? 'En cours' : 'Pas commencé'
  const aside = <Tag tone={status === 'running' ? 'rouge' : 'or'} className="px-[18px] py-2 text-[19px]">{label}</Tag>

  return (
    <section id="deroule" aria-labelledby="h-deroule" className="flex flex-col gap-[22px]">
      <SectionTitle number="03" id="h-deroule" aside={aside}>Déroulé</SectionTitle>

      {!started && (
        <div className="flex flex-col items-start gap-4 border-2 border-encre bg-white p-8">
          <p className="max-w-[560px] text-lg leading-[1.65] font-medium text-gris-texte">
            Le tournoi n'a pas encore commencé. Les poules et le tableau apparaîtront ici dès son lancement.
          </p>
          {canManage && (
            <>
              <Button
                type="button"
                onClick={() => { clearActionError(); setConfirmingStart(true) }}
                disabled={!isFull}
                className="h-[60px] px-8 text-[26px] font-black disabled:cursor-not-allowed disabled:opacity-50"
              >
                Lancer le tournoi
                <Icon name="arrowRight" size={24} strokeWidth={3} />
              </Button>
              {!isFull && (
                <p className="text-sm font-bold text-gris-texte">
                  {tournament.registered} / {tournament.capacity} inscrits : remplis les places avant de lancer le tournoi.
                </p>
              )}
            </>
          )}
        </div>
      )}

      {started && loadState === 'loading' && <Notice role="status">Chargement du déroulé…</Notice>}
      {started && loadState === 'error' && <Notice role="alert">{error}</Notice>}
      {started && loadState === 'ready' && view.isEmpty && <Notice role="status">Aucun match pour l'instant.</Notice>}

      {started && loadState === 'ready' && !view.isEmpty && (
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
                Organisateur : clique sur un match « À jouer » pour désigner son vainqueur.
              </p>
            )}
          </div>

          {canGenerateBracket && (
            <div className="flex flex-col items-start gap-3 border-2 border-encre bg-white p-6">
              <p className="text-base leading-normal font-semibold text-gris-texte">
                Tous les matchs de poule sont joués : le tableau peut être généré à partir du classement.
              </p>
              {actionError && (
                <p role="alert" className="text-sm font-bold text-rouge-profond">
                  {actionError}
                </p>
              )}
              <Button type="button" onClick={generateBracket} disabled={pending} className="h-[54px] px-6 text-2xl disabled:cursor-not-allowed disabled:opacity-50">
                {pending ? 'Génération…' : 'Générer le tableau'}
              </Button>
            </div>
          )}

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
