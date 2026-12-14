// Libellés et couleurs des statuts d'un tournoi (charte : sarcelle = ouvert).
export const STATUS = {
  open: { label: 'Ouvert', dot: 'bg-sarcelle', bar: 'bg-rouge' },
  soon: { label: 'Bientôt complet', dot: 'bg-[#e08a00]', bar: 'bg-rouge' },
  full: { label: 'Complet', dot: 'bg-gris-doux', bar: 'bg-encre' },
  running: { label: 'En cours', dot: 'bg-rouge', bar: 'bg-encre' },
  finished: { label: 'Terminé', dot: 'bg-gris-doux', bar: 'bg-encre' },
}

// Motifs de fond du bandeau en haut des cartes : chaque jeu garde toujours le même.
const CARD_PATTERNS = [
  {
    background: '#1A1214 repeating-linear-gradient(135deg,#E3102A 0 7px,transparent 7px 26px)',
  },
  {
    background: '#E3102A repeating-radial-gradient(circle at 85% 20%,rgba(255,255,255,.9) 0 3px,transparent 3px 20px)',
  },
  {
    background: '#FFB81C conic-gradient(#1A1214 25%,transparent 0 50%,#1A1214 0 75%,transparent 0)',
    backgroundSize: '44px 44px',
  },
  {
    background: '#FFD3D8 radial-gradient(#1A1214 1.7px,transparent 2.3px)',
    backgroundSize: '20px 20px',
  },
]

/** Motif du bandeau d'une carte selon l'identifiant du jeu (le premier motif si le tournoi n'a pas de jeu). */
export function getCardPattern(gameId) {
  return CARD_PATTERNS[(gameId ?? 0) % CARD_PATTERNS.length]
}
