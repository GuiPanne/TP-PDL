import { Link, Outlet } from 'react-router-dom'
import ProfileTabs from '../components/profile/ProfileTabs'
import Avatar from '../components/ui/Avatar'
import Icon from '../components/ui/Icon'
import SpeedLines from '../components/ui/SpeedLines'
import Tag from '../components/ui/Tag'
import { useAuth } from '../hooks/useAuth'

/** Cadre commun de l'espace personnel : bandeau, onglets, puis la page choisie (profil ou historique). */
export default function ProfileLayout() {
  const { user } = useAuth()
  const fullName = [user.firstName, user.lastName].filter(Boolean).join(' ')

  return (
    <>
      <section aria-label="Espace personnel" className="mx-auto flex w-full max-w-[1280px] flex-col gap-3.5 px-10">
        <Link
          to="/"
          className="disp inline-flex min-h-11 items-center gap-2 self-start text-xl font-extrabold text-gris-texte transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px]"
        >
          <Icon name="arrowLeft" strokeWidth={3} /> Tous les tournois
        </Link>

        <div className="cut-xl relative flex animate-rise flex-wrap items-center gap-8 overflow-hidden bg-encre px-14 pt-[52px] pb-[100px] text-white">
          <SpeedLines />

          <span className="cut-m relative bg-white p-1">
            <Avatar user={user} size={124} cut="cut-m-in" />
          </span>

          <div className="relative flex min-w-0 flex-[1_1_320px] flex-col items-start gap-4">
            <Tag tone="verre" className="px-4 py-[7px] text-lg">Mon espace</Tag>
            <h1 className="disp text-[clamp(56px,7vw,104px)] leading-[0.85] font-black break-words">{user.pseudo}</h1>
            <p className="text-[19px] leading-normal font-semibold text-[#f1e8e6]">
              {fullName && <>{fullName} · </>}
              {user.email}
            </p>
          </div>
        </div>
      </section>

      <div className="mx-auto w-full max-w-[1280px] px-10 pt-10">
        <ProfileTabs />
      </div>

      <Outlet />
    </>
  )
}