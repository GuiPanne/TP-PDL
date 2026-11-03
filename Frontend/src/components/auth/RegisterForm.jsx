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
  const { login } = useAuth()
  const navigate = useNavigate()
  const { values, bind, submit } = useFormState({ initialValues: INITIAL_REGISTER, validate: validateRegister })

  // Inscription factice : tant que l'API n'existe pas, on identifie directement l'administrateur.
  const handleValid = () => {
    login()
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

      <Button type="submit" className="h-[66px] w-full text-[28px] font-black">
        Créer mon compte
        <Icon name="arrowRight" size={26} strokeWidth={3} />
      </Button>
    </form>
  )
}
