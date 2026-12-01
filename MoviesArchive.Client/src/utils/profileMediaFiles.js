const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp']

export function validateProfileImage(file, kind) {
  const isCover = kind === 'cover'
  const limit = isCover ? 512 * 1024 : 5 * 1024 * 1024
  const label = isCover ? 'capa' : 'foto'
  if (!file || !IMAGE_TYPES.includes(file.type) || file.size === 0 || file.size > limit) {
    return `A ${label} deve ser JPEG, PNG ou WebP e ter no máximo ${isCover ? '512 KB' : '5 MB'}.`
  }
  return null
}

export async function loadPresetProfileImage(asset, kind, { signal } = {}) {
  if (!asset?.src?.startsWith('/profile-media/') || asset.src.includes('..')) {
    throw new Error('Esta imagem não está disponível. Escolha outra opção.')
  }
  const response = await fetch(asset.src, { signal })
  if (!response.ok) throw new Error('Não foi possível carregar esta imagem. Tente novamente.')
  const blob = await response.blob()
  const filename = asset.src.split('/').pop()
  const file = new File([blob], filename, { type: blob.type })
  const error = validateProfileImage(file, kind)
  if (error) throw new Error(error)
  return file
}
