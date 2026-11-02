/** Lignes de vitesse rouges en bas à gauche des bandeaux sombres. */
function Line({ className }) {
  return (
    <div aria-hidden="true" className={`absolute -skew-x-24 overflow-hidden ${className}`}>
      <i
        className="absolute top-0 bottom-0 left-0 w-[calc(100%+40px)] animate-slide"
        style={{ background: 'repeating-linear-gradient(90deg,#E3102A 0 12px,transparent 12px 40px)' }}
      />
    </div>
  )
}

export default function SpeedLines() {
  return (
    <>
      <Line className="bottom-[34px] -left-[90px] h-5 w-[560px]" />
      <Line className="bottom-[62px] -left-[60px] h-[9px] w-[380px]" />
    </>
  )
}