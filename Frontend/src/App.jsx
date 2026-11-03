import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/layout/Layout'
import TournamentPage from './pages/TournamentPage'
import TournamentsPage from './pages/TournamentsPage'

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<TournamentsPage />} />
        <Route path="tournois/:id" element={<TournamentPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  )
}