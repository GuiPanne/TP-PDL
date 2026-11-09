import { useRef, useState } from 'react'
import { AVATAR_PRESETS, imageAvatar, presetAvatar } from '../../lib/avatars'
import { ACCEPTED_IMAGE_TYPES, readAvatarImage } from '../../lib/image'
import { cx } from '../../lib/cx'
import Avatar from '../ui/Avatar'
import Button from '../ui/Button'
import Icon from '../ui/Icon'

/** Choix de la photo : envoyer une image, prendre un avatar proposé, ou retirer la photo. */
export default function AvatarPicker({ user, value, onChange }) {
  const inputRef = useRef(null)
  const [error, setError] = useState('')

  const handleFile = async (event) => {
    const file = event.target.files[0]
    event.target.value = '' // permet de re-choisir le même fichier
    if (!file) return

    setError('')
    try {
      onChange(imageAvatar(await readAvatarImage(file)))
    } catch (e) {
      setError(e.message)
    }
  }

  const choosePreset = (id) => {
    setError('')
    onChange(presetAvatar(id))
  }

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center gap-6">
        <span className="cut-m bg-encre p-0.5">
          <Avatar user={{ ...user, avatar: value }} size={112} cut="cut-m-in" />
        </span>

        <div className="flex flex-col items-start gap-3">
          <div className="flex flex-wrap gap-3">
            <Button type="button" onClick={() => inputRef.current.click()} className="h-12 px-5 text-xl">
              <Icon name="upload" size={20} /> Envoyer une image
            </Button>
            {value && (
              <Button type="button" variant="soft" onClick={() => onChange(null)} className="h-12 px-5 text-xl">
                <Icon name="trash" size={20} /> Retirer
              </Button>
            )}
          </div>
          <p className="text-sm font-semibold text-gris-doux">JPG, PNG, WebP ou GIF, 5 Mo maximum. Recadrée en carré.</p>
        </div>

        <input ref={inputRef} type="file" accept={ACCEPTED_IMAGE_TYPES.join(',')} onChange={handleFile} className="hidden" />
      </div>

      {error && (
        <p role="alert" className="text-sm font-bold text-rouge-profond">
          {error}
        </p>
      )}

      <div className="flex flex-col gap-2.5">
        <span id="titre-avatars" className="disp text-[22px] font-extrabold">
          Ou prends un avatar
        </span>
        <div role="radiogroup" aria-labelledby="titre-avatars" className="flex flex-wrap gap-3">
          {AVATAR_PRESETS.map((preset) => {
            const active = value?.type === 'preset' && value.id === preset.id
            return (
              <button
                key={preset.id}
                type="button"
                role="radio"
                aria-checked={active}
                aria-label={preset.label}
                onClick={() => choosePreset(preset.id)}
                className={cx(
                  'cut-s cursor-pointer border-0 p-[3px] transition duration-200 hover:-translate-x-0.5 hover:-translate-y-0.5',
                  active ? 'bg-rouge' : 'bg-encre',
                )}
              >
                <Avatar user={{ ...user, avatar: { type: 'preset', id: preset.id } }} size={56} />
              </button>
            )
          })}
        </div>
      </div>
    </div>
  )
}