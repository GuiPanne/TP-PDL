import { Link, NavLink, useMatch } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import { cx } from '../../lib/cx'
import Button from '../ui/Button'
import Logo from '../ui/Logo'
import Tag from '../ui/Tag'

const LINK = 'disp cut-s px-[22px] py-3 text-xl font-extrabold transition duration-200'

export default function Navbar() {
  const { user, isAuthenticated, isAdmin, logout } = useAuth()
  const isCreating = useMatch('/tournois/nouveau') !== null

  return (
    <header className="flex min-h-[92px] items-center py-3">
      <div className="mx-auto flex w-full max-w-[1280px] flex-wrap items-center justify-between gap-6 px-10">
        <Logo />

        <nav aria-label="Navigation principale" className="flex items-center gap-1.5">
          {/* Reste active sur la page d'un tournoi, mais pas sur la page de création. */}
          <NavLink
            to="/"
            className={({ isActive }) =>
              cx(LINK, isActive && !isCreating ? 'bg-encre text-white' : 'text-encre hover:bg-sable')
            }
          >
            Tournois
          </NavLink>
          {/* La création de tournoi est réservée aux administrateurs (le serveur refuse les autres). */}
          {isAdmin && (
            <NavLink
              to="/tournois/nouveau"
              className={({ isActive }) => cx(LINK, isActive ? 'bg-encre text-white' : 'text-encre hover:bg-sable')}
            >
              Créer un tournoi
            </NavLink>
          )}
        </nav>

        <div className="flex items-center gap-2.5">
          {isAuthenticated ? (
            <>
              <Tag tone="or" className="px-4 py-2 text-xl">
                {user.pseudo}
                {isAdmin && ' · Admin'}
              </Tag>
              <Button type="button" variant="soft" onClick={logout} className="px-[26px] py-[13px] text-xl">
                Déconnexion
              </Button>
            </>
          ) : (
            <>
              <Button as={Link} to="/connexion" variant="soft" className="px-[26px] py-[13px] text-xl">
                Connexion
              </Button>
              <Button as={Link} to="/inscription" className="px-7 py-[13px] text-xl">
                Inscription
              </Button>
            </>
          )}
        </div>
      </div>
    </header>
  )
}
