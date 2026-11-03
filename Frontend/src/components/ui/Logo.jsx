import { Link } from 'react-router-dom'

export function LogoMark({ size = 46 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 48 48" aria-hidden="true">
      <path d="M0 0H34L48 14V48H14L0 34Z" fill="#E3102A" />
      <path d="M36 24A12 12 0 1 1 31.7 14.8" fill="none" stroke="#fff" strokeWidth="4.5" />
      <path d="M34.76 17.37L33.89 11.42L28.75 17.54Z" fill="#fff" />
      <rect x="20.5" y="20.5" width="7" height="7" fill="#fff" transform="rotate(45 24 24)" />
    </svg>
  )
}

export function Wordmark({ className = 'text-[32px]' }) {
  return (
    <span className={`disp font-black leading-none ${className}`}>
      <span className="font-medium">La</span> Tournante
    </span>
  )
}

/** Logo cliquable (renvoie à l'accueil). */
export default function Logo() {
  return (
    <Link to="/" aria-label="La Tournante — accueil" className="flex items-center gap-3">
      <LogoMark />
      <Wordmark />
    </Link>
  )
}