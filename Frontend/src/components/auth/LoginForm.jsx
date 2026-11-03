import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { useFormState } from '../../hooks/useFormState'
import { EMAIL_MAX, INITIAL_LOGIN, PASSWORD_MAX, validateLogin } from '../../lib/authForm'
import Button from '../ui/Button'
import Field from '../ui/Field'
import Icon from '../ui/Icon'

const FIELD_IDS = { email: 'connexion-email', password: 'connexion-mot-de-passe' }

export default function LoginForm() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const { bind, submit } = useFormState({ initialValues: INITIAL_LOGIN, validate: validateLogin })

  // Connexion factice : tant que l'API n'existe pas, tout compte valide identifie l'administrateur.
  const handleValid = () => {
    login()
    navigate('/')
  }

  return (
    <form noValidate onSubmit={submit(FIELD_IDS, handleValid)} className="flex flex-col gap-5">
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
        autoComplete="current-password"
        maxLength={PASSWORD_MAX}
        required
        {...bind('password')}
      />

      <Button type="submit" className="h-[66px] w-full text-[28px] font-black">
        Se connecter
        <Icon name="arrowRight" size={26} strokeWidth={3} />
      </Button>
    </form>
  )
}
