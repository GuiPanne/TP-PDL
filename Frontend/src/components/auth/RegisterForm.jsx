import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { useFormState } from '../../hooks/useFormState'
import {
  EMAIL_MAX,
  INITIAL_REGISTER,
  PASSWORD_MAX,
  PASSWORD_MIN,
  PSEUDO_MAX,
  validateRegister,
} from '../../lib/authForm'
import Button from '../ui/Button'
import Field from '../ui/Field'
import Icon from '../ui/Icon'

// Dans l'ordre de la page (pour mettre le focus sur le premier champ en erreur).
const FIELD_IDS = {
  pseudo: 'inscription-pseudo',
  email: 'inscription-email',
  password: 'inscription-mot-de-passe',
  confirmation: 'inscription-confirmation',
}

export default function RegisterForm() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const { values, bind, submit, pending, formError } = useFormState({
    initialValues: INITIAL_REGISTER,
    validate: validateRegister,
  })

  // Le compte créé est connecté directement. Pseudo ou e-mail déjà pris : l'erreur s'affiche sous le champ.
  const handleValid = async ({ pseudo, email, password }) => {
    await register({ pseudo: pseudo.trim(), email: email.trim(), password })
    navigate('/')
  }

  return (
    <form noValidate onSubmit={submit(FIELD_IDS, handleValid)} className="flex flex-col gap-5">
      <Field
        id={FIELD_IDS.pseudo}
        label="Pseudo"
        autoComplete="username"
        maxLength={PSEUDO_MAX}
        counter={`${values.pseudo.length}/${PSEUDO_MAX}`}
        hint="Les autres joueurs verront ce nom."
        required
        {...bind('pseudo')}
      />
      <Field
        id={FIELD_IDS.email}
        label="E-mail"
        type="email"
        autoComplete="email"
        maxLength={EMAIL_MAX}
        required
        {...bind('email')}
      />
      <Field
        id={FIELD_IDS.password}
        label="Mot de passe"
        type="password"
        autoComplete="new-password"
        maxLength={PASSWORD_MAX}
        hint={`${PASSWORD_MIN} caractères minimum.`}
        required
        {...bind('password')}
      />
      <Field
        id={FIELD_IDS.confirmation}
        label="Confirmer le mot de passe"
        type="password"
        autoComplete="new-password"
        maxLength={PASSWORD_MAX}
        required
        {...bind('confirmation')}
      />

      {formError && (
        <p role="alert" className="border-2 border-rouge bg-white px-4 py-3 text-sm font-bold text-rouge-profond">
          {formError}
        </p>
      )}

      <Button
        type="submit"
        disabled={pending}
        className="h-[66px] w-full text-[28px] font-black disabled:cursor-not-allowed disabled:opacity-50"
      >
        {pending ? 'Création du compte…' : 'Créer mon compte'}
        {!pending && <Icon name="arrowRight" size={26} strokeWidth={3} />}
      </Button>
    </form>
  )
}
