import { NavLink } from 'react-router-dom'
import { cx } from '../../lib/cx'

const TABS = [
  { to: '/profil', label: 'Mon profil', end: true },
  { to: '/profil/a-venir', label: 'À venir', end: false },
  { to: '/profil/historique', label: 'Mes tournois', end: false },
  { to: '/profil/crees', label: 'Créés', end: false },
]

/** Onglets (vrais liens) : profil, tournois à venir, historique, tournois créés. */
export default function ProfileTabs() {
  return (
    <nav aria-label="Espace personnel" className="flex flex-wrap gap-2.5">
      {TABS.map((tab) => (
        <NavLink
          key={tab.to}
          to={tab.to}
          end={tab.end}
          className={({ isActive }) =>
            cx(
              'disp cut-s inline-flex h-12 items-center px-6 text-[21px] font-extrabold transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5',
              isActive ? 'bg-rouge text-white' : 'bg-sable text-encre hover:bg-sable-fonce',
            )
          }
        >
          {tab.label}
        </NavLink>
      ))}
    </nav>
  )
}