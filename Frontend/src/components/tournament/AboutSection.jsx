import SectionTitle from '../ui/SectionTitle'
import Tag from '../ui/Tag'

export default function AboutSection({ tournament: t }) {
  return (
    <section id="apropos" aria-labelledby="h-apropos" className="flex flex-col gap-[22px]">
      <SectionTitle number="01" id="h-apropos">À propos</SectionTitle>
      <div className="flex flex-col gap-5 border-2 border-encre bg-white p-8">
        <p className="text-lg leading-[1.65] font-medium text-gris-texte">{t.description}</p>
        <div className="flex flex-wrap gap-2.5">
          <Tag tone="or" className="px-[18px] py-2 text-[19px]">Jeu : {t.game}</Tag>
          {t.tags.map((tag) => (
            <Tag key={tag} className="px-[18px] py-2 text-[19px]">{tag}</Tag>
          ))}
        </div>
      </div>
    </section>
  )
}