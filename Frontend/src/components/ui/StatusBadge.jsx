import { STATUS } from '../../lib/status'
import { cx } from '../../lib/cx'

const TONES = {
  blanc: 'bg-white text-encre',
  sarcelle: 'bg-sarcelle-pale text-sarcelle-fonce',
}

/** « Ouvert », « Bientôt complet », « Complet » avec son losange de couleur. */
export default function StatusBadge({ status, label, tone = 'blanc', pulse = false, className }) {
  return (
    <span
      className={cx(
        'cut-s inline-flex items-center gap-2 px-3 py-2 text-[13px] font-extrabold',
        TONES[tone],
        className,
      )}
    >
      <span className={cx('size-[9px] rotate-45', STATUS[status].dot, pulse && 'animate-pulse-dot')} />
      {label ?? STATUS[status].label}
    </span>
  )
}