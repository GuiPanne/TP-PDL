const BASE = ['Inscriptions ouvertes', "Coupe d'hiver 1v1", 'Prochaine clôture le 14 déc.', 'Joue. Grimpe. Gagne.']
// La liste est répétée pour que le défilement paraisse sans fin.
const ITEMS = [...BASE, ...BASE, ...BASE, ...BASE]

/** Bandeau rouge qui défile tout en haut de la liste. */
export default function Ticker() {
  return (
    <div
      aria-hidden="true"
      className="flex h-[46px] items-center overflow-hidden bg-rouge whitespace-nowrap text-white"
    >
      <div className="flex flex-none animate-marquee">
        {ITEMS.map((text, i) => (
          <span key={i} className="disp inline-flex items-center gap-[18px] pr-12 text-xl font-extrabold">
            <span className="inline-block size-2.5 rotate-45 bg-encre" />
            {text}
          </span>
        ))}
      </div>
    </div>
  )
}