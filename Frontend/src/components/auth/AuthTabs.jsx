import { NavLink } from 'react-router-dom'
import { cx } from '../../lib/cx'

const TABS = [
  { to: '/connexion', label: 'Connexion' },
  { to: '/inscription', label: 'Inscription' },
]

/** Deux onglets qui sont de vrais liens : l'adresse change et le bouton « retour » marche. */
export default function AuthTabs() {
  return (
    <nav aria-label="Connexion ou inscription" className="grid grid-cols-2 gap-2">
      {TABS.map((tab) => (
        <NavLink
          key={tab.to}
          to={tab.to}
          className={({ isActive }) =>
            cx(
              'disp cut-s flex h-12 items-center justify-center text-[22px] font-extrabold transition duration-200',
              isActive ? 'bg-encre text-white' : 'bg-sable text-encre hover:bg-sable-fonce',
            )
          }
        >
          {tab.label}
        </NavLink>
      ))}
    </nav>
  )
}
