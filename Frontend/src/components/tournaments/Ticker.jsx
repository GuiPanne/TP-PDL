const SLOGAN = 'Joue. Grimpe. Gagne.'

/** Bandeau rouge qui défile tout en haut de la liste : les prochains tournois ouverts. */
export default function Ticker({ tournaments }) {
  const base = ['Inscriptions ouvertes', ...tournaments.slice(0, 3).map((t) => t.title), SLOGAN]
  // La liste est répétée pour que le défilement paraisse sans fin.
  const items = [...base, ...base, ...base, ...base]

  return (
    <div
      aria-hidden="true"
      className="flex h-[46px] items-center overflow-hidden bg-rouge whitespace-nowrap text-white"
    >
      <div className="flex flex-none animate-marquee">
        {items.map((text, i) => (
          <span key={i} className="disp inline-flex items-center gap-[18px] pr-12 text-xl font-extrabold">
            <span className="inline-block size-2.5 rotate-45 bg-encre" />
            {text}
          </span>
        ))}
      </div>
    </div>
  )
}
