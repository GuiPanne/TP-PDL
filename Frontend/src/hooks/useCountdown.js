import { useEffect, useState } from 'react'

const pad = (n) => String(n).padStart(2, '0')

function compute(target) {
  const diff = Math.max(new Date(target).getTime() - Date.now(), 0)
  const s = Math.floor(diff / 1000)
  return {
    jours: pad(Math.floor(s / 86400)),
    heures: pad(Math.floor((s % 86400) / 3600)),
    min: pad(Math.floor((s % 3600) / 60)),
    sec: pad(s % 60),
  }
}

/** Compte à rebours mis à jour chaque seconde jusqu'à une date ISO. */
export function useCountdown(target) {
  const [time, setTime] = useState(() => compute(target))

  useEffect(() => {
    const id = setInterval(() => setTime(compute(target)), 1000)
    return () => clearInterval(id)
  }, [target])

  return time
}