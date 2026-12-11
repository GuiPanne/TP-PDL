import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/layout/Layout'
import RequireAuth from './components/layout/RequireAuth'
import AuthPage from './pages/AuthPage'
import CreateTournamentPage from './pages/CreateTournamentPage'
import HistoryPage from './pages/HistoryPage'
import PlayerPage from './pages/PlayerPage'
import CreatedTournamentsPage from './pages/CreatedTournamentsPage'
import ProfileLayout from './pages/ProfileLayout'
import ProfilePage from './pages/ProfilePage'
import UpcomingPage from './pages/UpcomingPage'
import TournamentPage from './pages/TournamentPage'
import TournamentsPage from './pages/TournamentsPage'

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<TournamentsPage />} />
        <Route path="connexion" element={<AuthPage mode="connexion" />} />
        <Route path="inscription" element={<AuthPage mode="inscription" />} />
        <Route element={<RequireAuth adminOnly />}>
          <Route path="tournois/nouveau" element={<CreateTournamentPage />} />
        </Route>
        <Route element={<RequireAuth />}>
          <Route path="profil" element={<ProfileLayout />}>
            <Route index element={<ProfilePage />} />
            <Route path="a-venir" element={<UpcomingPage />} />
            <Route path="crees" element={<CreatedTournamentsPage />} />
            <Route path="historique" element={<HistoryPage />} />
          </Route>
          <Route path="joueurs/:id" element={<PlayerPage />} />
        </Route>
        <Route path="tournois/:id" element={<TournamentPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}