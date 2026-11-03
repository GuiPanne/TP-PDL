import { useEffect, useId, useRef } from 'react'

/** Fenêtre modale de la charte (élément <dialog> natif : Échap et focus gérés par le navigateur). */
export default function Dialog({ title, onClose, children }) {
  const ref = useRef(null)
  const titleId = useId()

  useEffect(() => {
    const dialog = ref.current
    if (!dialog.open) dialog.showModal()
  }, [])

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      onClose={onClose}
      onClick={(e) => e.target === ref.current && onClose()}
      className="m-auto w-[min(520px,calc(100vw-32px))] overflow-visible bg-transparent p-0 backdrop:bg-encre/60"
    >
      <div className="pr-2.5 pb-2.5">
        <div className="drop-shadow-panneau">
          <div className="cut-l bg-encre p-0.5">
            <div className="cut-l-in flex flex-col gap-5 bg-white p-8">
              <h2 id={titleId} className="disp text-[40px] leading-[0.95] font-black">
                {title}
              </h2>
              {children}
            </div>
          </div>
        </div>
      </div>
    </dialog>
  )
}
