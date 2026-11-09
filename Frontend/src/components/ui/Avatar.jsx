import { getInitials, getPreset, themeColor } from '../../lib/avatars'
import { cx } from '../../lib/cx'

// Dessins des avatars proposés (viewBox 48 × 48), dans la couleur du texte (currentColor).
const GLYPHS = {
  bolt: <path d="M27 5 11 27h11l-3 16L37 20H26z" fill="currentColor" />,
  diamond: <path d="M24 7 41 24 24 41 7 24z" fill="currentColor" />,
  ring: <circle cx="24" cy="24" r="13" fill="none" stroke="currentColor" strokeWidth="6" />,
  spark: <polygon points="24,5 29,19 43,24 29,29 24,43 19,29 5,24 19,19" fill="currentColor" />,
  chevrons: (
    <path d="M12 12 26 24 12 36M26 12 40 24 26 36" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="square" />
  ),
  cross: <path d="M24 9V39M9 24H39" fill="none" stroke="currentColor" strokeWidth="6" strokeLinecap="square" />,
  bars: <path d="M9 38 19 10h7L16 38zM23 38 33 10h7L30 38z" fill="currentColor" />,
  dot: <circle cx="24" cy="24" r="12" fill="currentColor" />,
}

/**
 * Photo de profil à coins coupés : image envoyée, avatar proposé, ou initiales.
 * `user` : { pseudo, firstName, lastName, avatar }. `cut` : la découpe des coins (cut-s, cut-m-in…).
 */
export default function Avatar({ user, size = 44, cut = 'cut-s', className }) {
  const { avatar } = user
  const preset = avatar?.type === 'preset' ? getPreset(avatar.id) : null

  return (
    <span
      aria-hidden="true"
      className={cx(cut, 'inline-flex flex-none items-center justify-center overflow-hidden select-none', className)}
      style={{
        width: size,
        height: size,
        background: preset ? themeColor(preset.bg) : 'var(--color-rouge)',
        color: preset ? themeColor(preset.fg) : '#fff',
      }}
    >
      {avatar?.type === 'image' ? (
        <img src={avatar.src} alt="" draggable={false} className="size-full object-cover" />
      ) : preset ? (
        <svg viewBox="0 0 48 48" className="size-full">{GLYPHS[preset.glyph]}</svg>
      ) : (
        <span className="disp leading-none font-black" style={{ fontSize: size * 0.42 }}>
          {getInitials(user)}
        </span>
      )}
    </span>
  )
}