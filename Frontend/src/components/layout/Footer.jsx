import { LogoMark, Wordmark } from '../ui/Logo'

export default function Footer() {
  return (
    <footer className="mt-24 bg-encre pt-14 text-white [clip-path:polygon(0_56px,100%_0,100%_100%,0_100%)]">
      <div className="mx-auto flex w-full max-w-[1280px] flex-wrap items-center justify-between gap-5 px-10 py-11">
        <div className="flex items-center gap-3">
          <LogoMark size={42} />
          <Wordmark className="text-[28px]" />
        </div>
        <span className="text-sm font-semibold text-sable">© 2026 La Tournante</span>
      </div>
    </footer>
  )
}