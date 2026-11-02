// Trophée 3D : 25 tranches de 10 faces, chacune posée en cercle autour de l'axe.

const SIDES = 10

// Rayon du trophée à une hauteur y (coupe, tige, socle).
function radiusAt(y) {
  if (y < 110) return 30 + 54 * Math.pow(1 - y / 110, 0.6)
  if (y < 130) return 26 - (y - 110) * 0.6
  if (y < 200) {
    const base = 14
    return y >= 158 && y <= 176 ? base + 12 * Math.sin((Math.PI * (y - 158)) / 18) : base
  }
  if (y < 225) {
    const t = (y - 200) / 25
    return 14 + 42 * t * t
  }
  if (y < 250) return 56
  if (y < 288) return 70
  return 72
}

function buildFaces() {
  const faces = []
  for (let i = 0; i < 25; i++) {
    const y = i * 12
    const r = radiusAt(y + 6)
    const distance = r * Math.cos(Math.PI / SIDES)
    const width = 2 * r * Math.sin(Math.PI / SIDES) + 2
    for (let k = 0; k < SIDES; k++) {
      const angle = k * (360 / SIDES)
      const light = 30 + 34 * (0.5 + 0.5 * Math.cos(((angle - 40) * Math.PI) / 180)) + (i % 2 ? 3 : 0)
      faces.push({
        key: `${i}-${k}`,
        style: {
          top: `${y}px`,
          width: `${width.toFixed(1)}px`,
          marginLeft: `${(-width / 2).toFixed(1)}px`,
          background: `hsl(41,100%,${light.toFixed(0)}%)`,
          transform: `rotateY(${angle}deg) translateZ(${distance.toFixed(1)}px)`,
        },
      })
    }
  }
  return faces
}

const FACES = buildFaces() // calculé une seule fois

export default function Trophy() {
  return (
    <div className="trophy-stage" aria-hidden="true">
      <div className="absolute inset-x-[14%] top-[5%] bottom-[9%] -skew-x-12 bg-rouge" />
      <div className="trophy-ring" />
      <div className="trophy-ring [animation-delay:1.8s]" />
      <div className="trophy-floor" />
      <div className="trophy-bob">
        <div className="trophy-spin">
          <div className="trophy-cap" />
          <div className="trophy-handle" style={{ left: -20 }} />
          <div className="trophy-handle" style={{ left: 156 }} />
          {FACES.map((f) => (
            <div key={f.key} className="trophy-face" style={f.style} />
          ))}
        </div>
      </div>
      <span className="trophy-spark" style={{ left: '8%', top: '12%' }} />
      <span className="trophy-spark" style={{ right: '10%', top: '24%', width: 16, height: 16, animationDelay: '.8s' }} />
      <span className="trophy-spark" style={{ left: '16%', bottom: '24%', width: 14, height: 14, animationDelay: '1.5s' }} />
      <span className="trophy-spark" style={{ right: '18%', bottom: '12%', animationDelay: '.4s' }} />
    </div>
  )
}