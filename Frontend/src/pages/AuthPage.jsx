import { Navigate } from 'react-router-dom'
import AuthShowcase from '../components/auth/AuthShowcase'
import AuthTabs from '../components/auth/AuthTabs'
import LoginForm from '../components/auth/LoginForm'
import RegisterForm from '../components/auth/RegisterForm'
import Tag from '../components/ui/Tag'
import { useAuth } from '../hooks/useAuth'

const TEXTS = {
  connexion: {
    tag: 'Connexion',
    title: 'Content de te revoir',
    intro: "Connecte-toi pour t'inscrire aux tournois.",
  },
  inscription: {
    tag: 'Inscription',
    title: 'Crée ton compte',
    intro: 'Quelques secondes, et tu peux rejoindre ton premier tournoi.',
  },
}

/** Page de connexion ou d'inscription selon `mode` (« connexion » ou « inscription »), donné par la route. */
export default function AuthPage({ mode }) {
  const { isAuthenticated } = useAuth()
  const { tag, title, intro } = TEXTS[mode]

  // Déjà connecté : rien à faire ici.
  if (isAuthenticated) return <Navigate to="/" replace />

  return (
    <section
      aria-label="Connexion et inscription"
      className="mx-auto flex w-full max-w-[1280px] flex-wrap items-start gap-11 px-10"
    >
      <AuthShowcase />

      <div className="max-w-[560px] min-w-0 flex-[1_1_440px] pr-2.5">
        <div className="drop-shadow-panneau">
          <div className="cut-l bg-encre p-0.5">
            <div className="cut-l-in flex flex-col gap-6 bg-white p-8">
              <AuthTabs />

              <div className="flex flex-col gap-3">
                <Tag tone="rouge" className="self-start px-3.5 py-[5px] text-xl font-black">{tag}</Tag>
                <h1 className="disp text-[44px] leading-[0.95] font-black">{title}</h1>
                <p className="text-base font-semibold text-gris-texte">{intro}</p>
              </div>

              {/* `key` : chaque onglet repart d'un formulaire vide. */}
              {mode === 'connexion' ? <LoginForm key="connexion" /> : <RegisterForm key="inscription" />}

              <p className="border-t-2 border-sable pt-[18px] text-[13px] leading-normal font-semibold text-gris-doux">
                Tu te connectes avec ton pseudo. La session reste ouverte quelques heures sur cet appareil.
              </p>
            </div>
          </div>
        </div>
      </div>
    </section>
  )
}
