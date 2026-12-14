import Avatar from '../ui/Avatar'
import Button from '../ui/Button'
import Icon from '../ui/Icon'
import Tag from '../ui/Tag'

/** Aperçu du profil en direct à côté du formulaire, avec le bouton d'enregistrement. */
export default function ProfilePreview({ user, values, formId, dirty, saved }) {
  const previewUser = { ...user, firstName: values.firstName, lastName: values.lastName, avatar: values.avatar }
  const fullName = [values.firstName.trim(), values.lastName.trim()].filter(Boolean).join(' ')
  const bio = values.bio.trim()

  return (
    <aside aria-label="Aperçu du profil" className="max-w-[430px] min-w-0 flex-[1_1_340px] self-start pr-2.5 lg:sticky lg:top-6">
      <div className="drop-shadow-panneau">
        <div className="cut-l bg-encre p-0.5">
          <div className="cut-l-in flex flex-col gap-[22px] bg-white p-8">
            <Tag tone="rouge" className="self-start px-3.5 py-[5px] text-xl font-black">Aperçu</Tag>

            <div className="flex flex-col items-start gap-4">
              <Avatar user={previewUser} size={88} />
              <div className="flex min-w-0 flex-col gap-1">
                <h2 className="disp text-[44px] leading-[0.95] font-black [overflow-wrap:anywhere]">{fullName || user.pseudo}</h2>
                {fullName && <span className="text-[15px] font-bold text-gris-doux">@{user.pseudo}</span>}
              </div>
            </div>

            <p className={bio ? 'text-[15px] leading-normal font-semibold text-gris-texte' : 'text-[15px] font-semibold text-gris-doux'}>
              {bio || 'Ta bio apparaîtra ici.'}
            </p>

            {saved && (
              <div role="status" className="cut-m flex animate-pop items-center gap-3 bg-sarcelle px-4 py-3 text-white">
                <Icon name="check" size={22} strokeWidth={3.4} />
                <strong className="text-[15px] font-extrabold">Profil enregistré.</strong>
              </div>
            )}

            <Button
              type="submit"
              form={formId}
              disabled={!dirty}
              className="h-[66px] text-3xl font-black disabled:cursor-not-allowed disabled:opacity-50 disabled:hover:translate-x-0 disabled:hover:translate-y-0"
            >
              Enregistrer
              <Icon name="arrowRight" size={26} strokeWidth={3} />
            </Button>

            <p className="border-t-2 border-sable pt-[18px] text-[13px] leading-normal font-semibold text-gris-doux">
              {dirty ? 'Tu as des modifications non enregistrées.' : 'Rien à enregistrer pour le moment.'}
            </p>
          </div>
        </div>
      </div>
    </aside>
  )
}