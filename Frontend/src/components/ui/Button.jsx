import { cx } from '../../lib/cx'

const VARIANTS = {
  red: 'bg-rouge text-white hover:bg-rouge-profond',
  soft: 'bg-sable text-encre hover:bg-sable-fonce',
}

/**
 * Bouton de la charte. `as` permet d'en faire un lien :
 *   <Button as={Link} to="/">...</Button>
 * Le reflet qui passe toutes les 3 s n'existe que sur la variante rouge.
 */
export default function Button({ as: Tag = 'button', variant = 'red', className, children, ...props }) {
  return (
    <Tag
      className={cx(
        'disp cut-m relative inline-flex cursor-pointer items-center justify-center gap-3.5 overflow-hidden border-0 font-extrabold',
        'transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px]',
        VARIANTS[variant],
        className,
      )}
      {...props}
    >
      {children}
      {variant === 'red' && (
        <span
          aria-hidden="true"
          className="pointer-events-none absolute top-0 bottom-0 w-[30%] -skew-x-20 bg-linear-to-r from-transparent via-white/55 to-transparent animate-shine"
        />
      )}
    </Tag>
  )
}