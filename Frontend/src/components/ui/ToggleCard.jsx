import Icon from './Icon'

/**
 * Case à cocher présentée comme une carte : sombre quand elle est cochée.
 * `type="radio"` (avec un `name` commun) en fait un choix unique.
 */
export default function ToggleCard({ title, text, checked, onChange, type = 'checkbox', name }) {
  return (
    <label className="group cut-m cursor-pointer bg-encre p-0.5 transition duration-200 hover:-translate-x-[3px] hover:-translate-y-[3px] has-focus-visible:bg-rouge">
      <input type={type} name={name} checked={checked} onChange={onChange} className="sr-only" />
      <span className="cut-m-in flex h-full items-start gap-4 bg-white p-5 transition-colors group-has-checked:bg-encre group-has-checked:text-white">
        <span
          aria-hidden="true"
          className="cut-s mt-0.5 inline-flex size-8 flex-none items-center justify-center bg-sable text-transparent group-has-checked:bg-rouge group-has-checked:text-white"
        >
          <Icon name="check" size={20} strokeWidth={3.6} />
        </span>
        <span className="flex flex-col gap-1">
          <strong className="disp text-[26px] leading-none font-black">{title}</strong>
          <span className="text-sm leading-normal font-semibold opacity-80">{text}</span>
        </span>
      </span>
    </label>
  )
}
