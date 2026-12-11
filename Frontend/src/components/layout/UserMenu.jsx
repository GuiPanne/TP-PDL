import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../../hooks/useAuth'
import Avatar from '../ui/Avatar'
import Icon from '../ui/Icon'
import Tag from '../ui/Tag'

const ITEM =
  'disp flex min-h-12 w-full cursor-pointer items-center gap-3 border-0 bg-transparent px-4 text-left text-xl font-extrabold text-encre transition duration-150 hover:bg-sable focus-visible:bg-sable'

/**
 * Photo de profil dans la barre du haut. Au clic, ouvre un menu : profil, tournois à venir, historique, tournois créés, déconnexion.
 * Se ferme avec Échap (le focus revient sur la photo), un clic à côté, ou le choix d'une entrée.
 */
export default function UserMenu() {
  const { user, isAdmin, logout } = useAuth()
  const [open, setOpen] = useState(false)
  const rootRef = useRef(null)
  const triggerRef = useRef(null)
  const menuRef = useRef(null)

  const close = () => setOpen(false)

  useEffect(() => {
    if (!open) return

    const handlePointerDown = (event) => {
      if (!rootRef.current.contains(event.target)) setOpen(false)
    }
    const handleKeyDown = (event) => {
      if (event.key === 'Escape') {
        setOpen(false)
        triggerRef.current.focus()
      }
    }

    document.addEventListener('mousedown', handlePointerDown)
    document.addEventListener('keydown', handleKeyDown)
    return () => {
      document.removeEventListener('mousedown', handlePointerDown)
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [open])

  // Flèches haut/bas, Début et Fin : on se déplace dans les entrées du menu.
  const handleMenuKeyDown = (event) => {
    const items = [...menuRef.current.querySelectorAll('[role="menuitem"]')]
    const index = items.indexOf(document.activeElement)
    const move = { ArrowDown: index + 1, ArrowUp: index - 1, Home: 0, End: items.length - 1 }[event.key]
    if (move === undefined) return

    event.preventDefault()
    items[(move + items.length) % items.length].focus()
  }

  // Ouvert au clavier (Entrée, Espace ou flèche bas), le focus passe directement sur la première entrée.
  const openFromKeyboard = (event) => {
    if (event.key !== 'ArrowDown') return
    event.preventDefault()
    setOpen(true)
    requestAnimationFrame(() => menuRef.current?.querySelector('[role="menuitem"]')?.focus())
  }

  const handleLogout = () => {
    close()
    logout()
  }

  return (
    <div ref={rootRef} className="relative">
      <button
        ref={triggerRef}
        type="button"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-label={`Menu du compte de ${user.pseudo}`}
        onClick={() => setOpen((value) => !value)}
        onKeyDown={openFromKeyboard}
        className="flex cursor-pointer items-center gap-2 border-0 bg-transparent p-0 transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5"
      >
        <span className={`cut-s p-0.5 transition ${open ? 'bg-rouge' : 'bg-encre'}`}>
          <Avatar user={user} size={44} cut="cut-s" />
        </span>
        <Icon name="chevronDown" size={20} strokeWidth={3} className={`transition duration-200 ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <div className="absolute top-full right-0 z-50 mt-3 w-[290px] animate-pop drop-shadow-carte">
          <div className="cut-m bg-encre p-0.5">
            <div ref={menuRef} role="menu" aria-label="Mon compte" onKeyDown={handleMenuKeyDown} className="cut-m-in bg-white">
              <div className="flex items-center gap-3 border-b-2 border-sable px-4 py-4">
                <Avatar user={user} size={52} />
                <div className="flex min-w-0 flex-col gap-1">
                  <strong className="disp truncate text-2xl leading-none font-black">{user.pseudo}</strong>
                  {user.email && <span className="truncate text-[13px] font-semibold text-gris-doux">{user.email}</span>}
                  {isAdmin && (
                    <Tag tone="or" className="self-start px-2 py-0.5 text-sm">
                      Admin
                    </Tag>
                  )}
                </div>
              </div>

              <div className="flex flex-col py-1.5">
                <Link to="/profil" role="menuitem" onClick={close} className={ITEM}>
                  <Icon name="user" size={22} /> Mon profil
                </Link>
                <Link to="/profil/a-venir" role="menuitem" onClick={close} className={ITEM}>
                  <Icon name="calendar" size={22} /> Mes tournois à venir
                </Link>
                <Link to="/profil/historique" role="menuitem" onClick={close} className={ITEM}>
                  <Icon name="trophy" size={22} /> Mes tournois
                </Link>
                <Link to="/profil/crees" role="menuitem" onClick={close} className={ITEM}>
                  <Icon name="format" size={22} /> Mes tournois créés
                </Link>
              </div>

              <div className="border-t-2 border-sable py-1.5">
                <button type="button" role="menuitem" onClick={handleLogout} className={`${ITEM} text-rouge-profond`}>
                  <Icon name="logout" size={22} /> Se déconnecter
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}