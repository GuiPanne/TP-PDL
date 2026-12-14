// Prépare l'image de profil choisie par l'utilisateur : on la recadre en carré et on la réduit,
// pour qu'elle reste légère (elle est gardée dans le navigateur tant qu'il n'y a pas d'API).

export const MAX_IMAGE_BYTES = 5 * 1024 * 1024
export const ACCEPTED_IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif']
const AVATAR_SIZE = 256

function loadImage(url) {
  return new Promise((resolve, reject) => {
    const image = new Image()
    image.onload = () => resolve(image)
    image.onerror = () => reject(new Error("Impossible de lire cette image."))
    image.src = url
  })
}

/** Renvoie l'image recadrée en carré 256 px, sous forme d'adresse « data: » prête pour un <img>. */
export async function readAvatarImage(file) {
  if (!ACCEPTED_IMAGE_TYPES.includes(file.type)) throw new Error('Choisis une image JPG, PNG, WebP ou GIF.')
  if (file.size > MAX_IMAGE_BYTES) throw new Error('Cette image est trop lourde (5 Mo maximum).')

  const url = URL.createObjectURL(file)
  try {
    const image = await loadImage(url)
    const side = Math.min(image.naturalWidth, image.naturalHeight)
    const sx = (image.naturalWidth - side) / 2
    const sy = (image.naturalHeight - side) / 2

    const canvas = document.createElement('canvas')
    canvas.width = AVATAR_SIZE
    canvas.height = AVATAR_SIZE
    canvas.getContext('2d').drawImage(image, sx, sy, side, side, 0, 0, AVATAR_SIZE, AVATAR_SIZE)
    return canvas.toDataURL('image/jpeg', 0.85)
  } finally {
    URL.revokeObjectURL(url)
  }
}