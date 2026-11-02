import { DEFAULT_RULES } from '../../data/tournaments'
import SectionTitle from '../ui/SectionTitle'

export default function RulesSection({ rules = DEFAULT_RULES }) {
  return (
    <section id="reglement" aria-labelledby="h-reglement" className="flex flex-col gap-[22px]">
      <SectionTitle number="02" id="h-reglement">Règlement</SectionTitle>
      <ol className="m-0 flex list-none flex-col gap-3 p-0">
        {rules.map((rule, i) => (
          <li key={rule.title} className="flex items-start gap-5 border-2 border-encre bg-white px-6 py-5">
            <span className="disp cut-s inline-flex size-[52px] flex-none items-center justify-center bg-encre text-[32px] font-black text-white">
              {i + 1}
            </span>
            <div className="flex flex-col gap-1 pt-0.5">
              <h3 className="disp text-[28px] leading-none font-black">{rule.title}</h3>
              <p className="text-base leading-[1.55] font-medium text-gris-texte">{rule.text}</p>
            </div>
          </li>
        ))}
      </ol>
    </section>
  )
}