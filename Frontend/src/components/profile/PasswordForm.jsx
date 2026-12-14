import { useState } from 'react'
import { useFormState } from '../../hooks/useFormState'
import { PASSWORD_MAX, PASSWORD_MIN } from '../../lib/authForm'
import { INITIAL_PASSWORD, validatePassword } from '../../lib/profileForm'
import Button from '../ui/Button'
import Field from '../ui/Field'
import Icon from '../ui/Icon'
import SectionTitle from '../ui/SectionTitle'

// Dans l'ordre de la page (pour mettre le focus sur le premier champ en erreur).
const FIELD_IDS = {
  current: 'mot-de-passe-actuel',
  next: 'nouveau-mot-de-passe',
  confirmation: 'confirmation-mot-de-passe',
}

/** Formulaire indépendant : le mot de passe se change à part des infos du profil. */
export default function PasswordForm() {
  const [changed, setChanged] = useState(false)
  const { bind, submit, reset } = useFormState({ initialValues: INITIAL_PASSWORD, validate: validatePassword })

  // Changement factice : tant que l'API n'existe pas, l'ancien mot de passe n'est pas vérifié.
  // Plus tard : PUT /api/users/me/password avec { currentPassword, newPassword }.
  const handleValid = () => {
    reset()
    setChanged(true)
  }

  return (
    <form noValidate onSubmit={submit(FIELD_IDS, handleValid)} className="flex min-w-0 flex-col gap-6">
      <SectionTitle number="02" id="titre-mot-de-passe">Mot de passe</SectionTitle>

      <Field
        id={FIELD_IDS.current}
        label="Mot de passe actuel"
        type="password"
        autoComplete="current-password"
        maxLength={PASSWORD_MAX}
        {...bind('current')}
      />

      <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-6">
        <Field
          id={FIELD_IDS.next}
          label="Nouveau mot de passe"
          type="password"
          autoComplete="new-password"
          maxLength={PASSWORD_MAX}
          hint={`${PASSWORD_MIN} caractères minimum.`}
          {...bind('next')}
        />
        <Field
          id={FIELD_IDS.confirmation}
          label="Confirmer"
          type="password"
          autoComplete="new-password"
          maxLength={PASSWORD_MAX}
          {...bind('confirmation')}
        />
      </div>

      {changed && (
        <div role="status" className="cut-m flex animate-pop items-center gap-3 bg-sarcelle px-4 py-3 text-white">
          <Icon name="check" size={22} strokeWidth={3.4} />
          <strong className="text-[15px] font-extrabold">Mot de passe changé.</strong>
        </div>
      )}

      <Button type="submit" onClick={() => setChanged(false)} className="h-[58px] self-start px-8 text-2xl font-black">
        Changer le mot de passe
      </Button>

      <p className="text-[13px] font-semibold text-gris-doux">
        Changement factice pour l'instant : l'ancien mot de passe n'est pas vérifié.
      </p>
    </form>
  )
}