import { useNavigate } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { useFormState } from '../../hooks/useFormState'
import { INITIAL_LOGIN, PASSWORD_MAX, PSEUDO_MAX, validateLogin } from '../../lib/authForm'
import Button from '../ui/Button'
import Field from '../ui/Field'
import Icon from '../ui/Icon'

const FIELD_IDS = { pseudo: 'connexion-pseudo', password: 'connexion-mot-de-passe' }

export default function LoginForm() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const { bind, submit, pending, formError } = useFormState({ initialValues: INITIAL_LOGIN, validate: validateLogin })

  // Les erreurs de l'API (identifiants refusés…) sont affichées par useFormState.
  const handleValid = async ({ pseudo, password }) => {
    await login({ pseudo: pseudo.trim(), password })
    navigate('/')
  }

  return (
    <form noValidate onSubmit={submit(FIELD_IDS, handleValid)} className="flex flex-col gap-5">
      <Field
        id={FIELD_IDS.pseudo}
        label="Pseudo"
        autoComplete="username"
        maxLength={PSEUDO_MAX}
        required
        {...bind('pseudo')}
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
        {pending ? 'Connexion…' : 'Se connecter'}
        {!pending && <Icon name="arrowRight" size={26} strokeWidth={3} />}
      </Button>
    </form>
  )
}
