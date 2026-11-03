import SpeedLines from '../ui/SpeedLines'
import Tag from '../ui/Tag'
import Trophy from '../ui/Trophy'

/** Grand bandeau sombre à gauche de la page : pure décoration. */
export default function AuthShowcase() {
  return (
    <div className="cut-xl relative flex min-w-0 flex-[1_1_420px] animate-rise flex-col gap-6 overflow-hidden bg-encre px-14 pt-[52px] pb-[88px] text-white">
      <SpeedLines />

      <div className="relative flex flex-col items-start gap-5">
        <Tag tone="or" className="px-4 py-[7px] text-lg font-black">Rejoins le jeu</Tag>
        <p aria-hidden="true" className="disp text-[clamp(56px,6.4vw,100px)] leading-[0.84] font-black">
          Joue.
          <br />
          Grimpe.
          <br />
          <span className="text-rouge-clair">Gagne.</span>
        </p>
        <p className="max-w-[400px] text-lg leading-[1.55] text-[#f1e8e6]">
          Un compte, et tu t'inscris aux tournois en un clic.
        </p>
      </div>

      <div className="relative mt-2">
        <Trophy />
      </div>
    </div>
  )
}
