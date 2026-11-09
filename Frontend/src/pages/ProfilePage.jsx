import { useState } from 'react'
import PasswordForm from '../components/profile/PasswordForm'
import ProfileForm from '../components/profile/ProfileForm'
import ProfilePreview from '../components/profile/ProfilePreview'
import { useAuth } from '../hooks/useAuth'
import { useFormState } from '../hooks/useFormState'
import { isProfileDirty, toProfilePayload, toProfileValues, validateProfile } from '../lib/profileForm'

const FORM_ID = 'formulaire-profil'

// Dans l'ordre de la page (pour mettre le focus sur le premier champ en erreur).
const FIELD_IDS = { firstName: 'prenom', lastName: 'nom', bio: 'bio' }

/** Profil de l'utilisateur connecté (page protégée par RequireAuth). */
export default function ProfilePage() {
  const { user, updateProfile } = useAuth()
  const { values, bind, submit, setValue } = useFormState({
    initialValues: toProfileValues(user),
    validate: validateProfile,
  })
  const [justSaved, setJustSaved] = useState(false)

  const dirty = isProfileDirty(values, user)

  const handleValid = (validValues) => {
    updateProfile(toProfilePayload(validValues))
    setJustSaved(true)
  }

  return (
    <div className="mx-auto flex w-full max-w-[1280px] flex-wrap items-start gap-11 px-10 pt-12">
      <div className="flex min-w-0 flex-[999_1_600px] flex-col gap-[56px]">
        <ProfileForm
          id={FORM_ID}
          user={user}
          values={values}
          bind={bind}
          setValue={setValue}
          fieldIds={FIELD_IDS}
          onSubmit={submit(FIELD_IDS, handleValid)}
        />
        <PasswordForm />
      </div>

      {/* Le message « enregistré » disparaît dès qu'on modifie à nouveau le formulaire. */}
      <ProfilePreview user={user} values={values} formId={FORM_ID} dirty={dirty} saved={justSaved && !dirty} />
    </div>
  )
}