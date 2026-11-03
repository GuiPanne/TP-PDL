const SECTIONS = [
  { id: 'apropos', label: 'À propos' },
  { id: 'reglement', label: 'Règlement' },
  { id: 'inscrits', label: 'Inscrits' },
  { id: 'deroule', label: 'Déroulé' },
]

/** Pastilles qui font défiler la page jusqu'à chaque section. */
export default function SectionNav() {
  return (
    <nav aria-label="Sections du tournoi" className="flex flex-wrap gap-2.5">
      {SECTIONS.map((s) => (
        <a
          key={s.id}
          href={`#${s.id}`}
          className="disp cut-s inline-flex h-12 items-center bg-sable px-6 text-[21px] font-extrabold transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5 hover:bg-encre hover:text-white"
        >
          {s.label}
        </a>
      ))}
    </nav>
  )
}