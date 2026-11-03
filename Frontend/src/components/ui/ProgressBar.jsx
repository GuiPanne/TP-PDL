import { cx } from '../../lib/cx'

/** Jauge inclinée. `barClass` change la couleur de la barre (bg-rouge par défaut). */
export default function ProgressBar({ percent, barClass = 'bg-rouge', className }) {
  return (
    <div className={cx('skew-gauge overflow-hidden bg-sable', className)}>
      <div
        className={cx('h-full origin-left animate-fill transition-[width] duration-500', barClass)}
        style={{ width: `${percent}%` }}
        role="progressbar"
        aria-valuenow={percent}
        aria-valuemin={0}
        aria-valuemax={100}
      />
    </div>
  )
}