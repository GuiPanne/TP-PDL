/** Titre de section numéroté : « 01 À propos ». */
export default function SectionTitle({ number, id, children, aside }) {
  return (
    <div className="flex flex-wrap items-center justify-between gap-3">
      <div className="flex items-center gap-4">
        <span className="disp cut-s bg-rouge px-4 py-1.5 text-2xl font-black text-white">{number}</span>
        <h2 id={id} className="disp text-[60px] leading-[0.95] font-black">
          {children}
        </h2>
      </div>
      {aside}
    </div>
  )
}