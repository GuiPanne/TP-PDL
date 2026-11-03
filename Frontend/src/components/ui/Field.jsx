import { cx } from '../../lib/cx'

/**
 * Champ de formulaire de la charte : libellé, contrôle, aide et erreur.
 * `as` choisit le contrôle ('input' par défaut, ou 'textarea'). Les autres props vont au contrôle.
 */
export default function Field({ id, label, as: Control = 'input', hint, error, counter, className, ...props }) {
  const messageId = error ? `${id}-erreur` : hint ? `${id}-aide` : undefined

  return (
    <div className="flex flex-col gap-2">
      <div className="flex items-baseline justify-between gap-3">
        <label htmlFor={id} className="disp text-[22px] font-extrabold">
          {label}
        </label>
        {counter && <span className="text-[13px] font-bold text-gris-doux">{counter}</span>}
      </div>

      <Control
        id={id}
        aria-invalid={error ? true : undefined}
        aria-describedby={messageId}
        className={cx(
          'w-full min-w-0 rounded-none border-2 border-encre bg-white px-5 text-base font-semibold text-encre outline-0 transition',
          'placeholder:font-medium placeholder:text-gris-doux focus:border-rouge focus:shadow-[5px_5px_0_var(--color-rouge)]',
          'aria-invalid:border-rouge',
          Control === 'textarea' ? 'min-h-[110px] resize-y py-4 leading-normal' : 'h-[58px]',
          className,
        )}
        {...props}
      />

      {error ? (
        <p id={messageId} role="alert" className="text-sm font-bold text-rouge-profond">
          {error}
        </p>
      ) : (
        hint && (
          <p id={messageId} className="text-sm font-semibold text-gris-doux">
            {hint}
          </p>
        )
      )}
    </div>
  )
}
