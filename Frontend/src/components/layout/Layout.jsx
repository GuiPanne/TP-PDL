import { Outlet } from 'react-router-dom'
import Footer from './Footer'
import Navbar from './Navbar'

/** Structure commune à toutes les pages : barre du haut, contenu, pied de page. */
export default function Layout() {
  return (
    <div className="flex flex-col overflow-hidden">
      <Navbar />
      <main>
        <Outlet />
      </main>
      <Footer />
    </div>
  )
}