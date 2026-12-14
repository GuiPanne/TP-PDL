import { BIO_MAX, FIRST_NAME_MAX, LAST_NAME_MAX } from '../../lib/profileForm'
import Field from '../ui/Field'
import SectionTitle from '../ui/SectionTitle'
import AvatarPicker from './AvatarPicker'

const READ_ONLY = 'disabled:bg-sable disabled:text-gris-texte'

/**
 * Photo et informations personnelles. L'état vit dans la page (l'aperçu à côté en a besoin) :
 * ici on affiche les champs. Pseudo et e-mail sont visibles mais non modifiables.
 */
export default function ProfileForm({ id, user, values, bind, setValue, fieldIds, onSubmit }) {
  return (
    <form id={id} noValidate onSubmit={onSubmit} className="flex min-w-0 flex-col gap-6">
      <SectionTitle number="01" id="titre-infos">Mes infos</SectionTitle>

      <AvatarPicker user={user} value={values.avatar} onChange={(avatar) => setValue('avatar', avatar)} />

      <div className="grid grid-cols-[repeat(auto-fit,minmax(min(260px,100%),1fr))] gap-6">
        <Field
          id="pseudo"
          label="Pseudo"
          value={user.pseudo}
          disabled
          hint="Le pseudo ne peut pas être modifié."
          className={READ_ONLY}
        />
        {user.email && (
          <Field
            id="email"
            label="E-mail"
            value={user.email}
            disabled
            hint="L'e-mail ne peut pas être modifié."
            className={READ_ONLY}
          />
        )}
        <Field
          id={fieldIds.firstName}
          label="Prénom"
          autoComplete="given-name"
          maxLength={FIRST_NAME_MAX}
          hint="Facultatif."
          {...bind('firstName')}
        />
        <Field
          id={fieldIds.lastName}
          label="Nom"
          autoComplete="family-name"
          maxLength={LAST_NAME_MAX}
          hint="Facultatif."
          {...bind('lastName')}
        />
      </div>

      <Field
        id={fieldIds.bio}
        label="Bio"
        as="textarea"
        placeholder="Quelques mots sur toi, ton style de jeu…"
        maxLength={BIO_MAX}
        counter={`${values.bio.length}/${BIO_MAX}`}
        hint="Facultatif."
        {...bind('bio')}
      />
    </form>
  )
}