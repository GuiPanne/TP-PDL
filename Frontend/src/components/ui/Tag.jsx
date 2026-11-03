import { cx } from '../../lib/cx'

const TONES = {
  or: 'bg-or text-encre',
  sable: 'bg-sable text-encre',
  verre: 'bg-white/15 text-white',
  rouge: 'bg-rouge text-white',
  encre: 'bg-encre text-white',
}

/** Pastille à coins coupés. La taille se règle avec className. */
export default function Tag({ tone = 'sable', className, children }) {
  return <span className={cx('disp cut-s inline-block font-extrabold', TONES[tone], className)}>{children}</span>
}