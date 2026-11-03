import SectionTitle from '../ui/SectionTitle'
import Tag from '../ui/Tag'

const TBD = 'À déterminer'

// Tableau vide tant que le tirage au sort n'a pas eu lieu.
const COLUMNS = [
  { title: 'Quarts de finale', matches: Array(4).fill([TBD, TBD]), linked: true },
  { title: 'Demi-finales', matches: [['Vainqueur QF 1', 'Vainqueur QF 2'], ['Vainqueur QF 3', 'Vainqueur QF 4']], linked: true },
  { title: 'Finale', matches: [['Vainqueur DF 1', 'Vainqueur DF 2']], final: true },
]

function Slot({ label, bordered }) {
  return (
    <div className={`flex items-center gap-2.5 px-3 py-[11px] ${bordered ? 'border-b-2 border-sable' : ''}`}>
      <span className="disp inline-flex size-[26px] flex-none items-center justify-center bg-sable text-base font-black">—</span>
      <span className="text-sm font-bold text-gris-doux">{label}</span>
    </div>
  )
}

export default function BracketSection({ tournament: t }) {
  return (
    <section id="tableau" aria-labelledby="h-tableau" className="flex flex-col gap-[22px]">
      <SectionTitle
        number="04"
        id="h-tableau"
        aside={<Tag tone="or" className="px-[18px] py-2 text-[19px]">{t.drawLabel}</Tag>}
      >
        Tableau
      </SectionTitle>

      <div className="overflow-x-auto border-2 border-encre bg-white p-8">
        <div className="flex min-w-[740px] items-stretch gap-[72px] pr-1">
          {COLUMNS.map((col) => (
            <div key={col.title} className="flex min-w-[200px] flex-[1_1_0] flex-col gap-3.5">
              <span className={`disp text-[22px] font-black ${col.final ? 'text-rouge-profond' : ''}`}>{col.title}</span>
              <div className="flex flex-1 flex-col justify-around gap-4">
                {col.matches.map(([a, b], i) => (
                  <div
                    key={i}
                    className={`relative border-[3px] bg-white ${col.final ? 'border-rouge' : 'border-encre'} ${
                      col.linked
                        ? "after:absolute after:top-1/2 after:-right-9 after:w-9 after:border-t-[3px] after:border-encre after:content-['']"
                        : ''
                    }`}
                  >
                    <Slot label={a} bordered />
                    <Slot label={b} />
                  </div>
                ))}
              </div>
            </div>
          ))}
        </div>
        <p className="mt-6 text-sm font-semibold text-gris-texte">
          Phase finale (top 8) · le tableau complet se remplit après le tirage au sort.
        </p>
      </div>
    </section>
  )
}