import { NavLink } from 'react-router-dom'
import Button from '../ui/Button'
import Logo from '../ui/Logo'

export default function Navbar() {
  return (
    <header className="flex h-[92px] items-center">
      <div className="mx-auto flex w-full max-w-[1280px] flex-wrap items-center justify-between gap-6 px-10">
        <Logo />

        <nav aria-label="Navigation principale" className="flex items-center gap-1.5">
          {/* Une seule entrée pour l'instant : elle reste active sur la page d'un tournoi. */}
          <NavLink
            to="/"
            className="disp cut-s bg-encre px-[22px] py-3 text-xl font-extrabold text-white"
          >
            Tournois
          </NavLink>
        </nav>

        <div className="flex items-center gap-2.5">
          <Button as="a" href="#" variant="soft" className="px-[26px] py-[13px] text-xl">
            Connexion
          </Button>
          <Button as="a" href="#" className="px-7 py-[13px] text-xl">
            Inscription
          </Button>
        </div>
      </div>
    </header>
  )
}