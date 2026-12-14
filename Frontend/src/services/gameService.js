// Appels liés aux jeux vidéo (table Jeu).
//
// Routes du backend (GamesController) :
//   GET /api/games   [{ "id": 5, "name": "Overwatch 2" }], par ordre alphabétique

import { toGame } from './mappers'
import { request } from './http'

export async function getGames(signal) {
  const games = await request('/api/games', { signal })
  return games.map(toGame)
}
