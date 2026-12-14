/** Petit badge qui signale un joueur fictif (ajouté pour une démonstration). */
export default function FictionalBadge({ className = '' }) {
  return (
    <span
      title="Joueur fictif ajouté pour la démonstration"
      className={`disp cut-s inline-flex flex-none items-center bg-sable px-1.5 py-0.5 text-[11px] leading-none font-extrabold tracking-wide text-gris-texte uppercase ${className}`}
    >
      Fictif
    </span>
  )
}
