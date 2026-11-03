import { Link } from 'react-router-dom'
import Button from '../ui/Button'
import Icon from '../ui/Icon'

/** Message affiché une fois le tournoi créé. */
export default function CreatedBanner({ tournament, onCreateAnother }) {
  return (
    <div role="status" className="cut-l flex animate-pop flex-wrap items-center gap-6 bg-sarcelle px-10 py-9 text-white">
      <span className="cut-m inline-flex h-16 w-[72px] flex-none items-center justify-center bg-white text-sarcelle">
        <Icon name="check" size={38} strokeWidth={3.4} />
      </span>
      <div className="flex min-w-0 flex-[1_1_320px] flex-col gap-1">
        <strong className="disp text-5xl leading-none font-black break-words">Tournoi créé !</strong>
        <span className="text-base font-bold">« {tournament.title} » est prêt.</span>
      </div>
      <div className="flex flex-wrap gap-3">
        <Button as={Link} to={`/tournois/${tournament.id}`} variant="soft" className="h-[54px] px-6 text-2xl">
          Voir le tournoi
        </Button>
        <Button type="button" onClick={onCreateAnother} className="h-[54px] px-6 text-2xl">
          <Icon name="plus" size={22} strokeWidth={3} /> En créer un autre
        </Button>
      </div>
    </div>
  )
}
