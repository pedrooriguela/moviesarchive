export const DEFAULT_PREFERENCES = {
  displayName: '', bio: '', favoriteGenres: [], themeKey: 'classic', fontScale: 'normal',
  profileAccentColor: '#D62728', isPrivate: true,
  avatarBackgroundColor: '#3A3A3A', coverPositionX: 50, coverPositionY: 50,
  photoVisibility: 'public', coverVisibility: 'public', bioVisibility: 'public',
  genresVisibility: 'private', birthdayVisibility: 'particular', reviewsVisibility: 'private',
  listsVisibility: 'private', watchlistVisibility: 'particular', connectionsVisibility: 'private',
  activityVisibility: 'private', showListCovers: true, showWatchlistPreview: true,
}

const VISIBILITY_FIELDS = Object.keys(DEFAULT_PREFERENCES).filter((key) => key.endsWith('Visibility'))
export function getProfileState(preferences) {
  const levels = VISIBILITY_FIELDS.map((key) => preferences[key] ?? DEFAULT_PREFERENCES[key])
  if (levels.includes('private')) return 'private'
  return levels.every((level) => level === 'particular') ? 'particular' : 'public'
}

export function sectionVisibilityOptions(preferences) {
  return getProfileState(preferences) === 'public'
    ? ['public', 'particular'] : ['public', 'private', 'particular']
}

export function changeVisibility(current, field, value) {
  const state = getProfileState(current)
  if (field === 'isPrivate' && state === 'particular') return current
  if (VISIBILITY_FIELDS.includes(field) && !sectionVisibilityOptions(current).includes(value)) return current
  const next = { ...current, [field]: value }
  if (field === 'isPrivate') {
    for (const key of VISIBILITY_FIELDS) {
      if (current[key] !== 'particular') next[key] = value ? DEFAULT_PREFERENCES[key] : 'public'
    }
    next.applyPrivacyPreset = true
  } else if (VISIBILITY_FIELDS.includes(field)) {
    // A section edited after the general preset must retain that later choice.
    next.applyPrivacyPreset = false
  }
  next.profileState = getProfileState(next)
  next.isPrivate = next.profileState === 'private'
  return next
}

export function requiresPrivateSectionChoice(current) {
  return getProfileState(current) === 'public' &&
    getProfileState(changeVisibility(current, 'isPrivate', true)) !== 'private'
}

export function choosePrivateSection(current, field) {
  if (!requiresPrivateSectionChoice(current) || !VISIBILITY_FIELDS.includes(field) || current[field] !== 'public') return current
  const next = changeVisibility(current, 'isPrivate', true)
  // The explicit section choice overrides its preset and must survive the save.
  return { ...next, [field]: 'private', isPrivate: true, profileState: 'private', applyPrivacyPreset: false }
}

const THEMES = [
  { key: 'classic', title: 'Clássico original', text: 'Bege, painéis cinza, azul e tipografia pixelada.' },
  { key: 'dark', title: 'Escuro', text: 'Grafite confortável com detalhes dourados.' },
  { key: 'cinema', title: 'Cinema', text: 'Preto, vermelho profundo e dourado.' },
  { key: 'retro', title: 'Retrô', text: 'Creme, vermelho envelhecido e tons quentes.' },
  { key: 'pop', title: 'Pop/Roxo', text: 'Roxo, lilás e gradientes vibrantes.' },
  { key: 'contrast', title: 'Alto contraste', text: 'Preto, branco e amarelo para leitura clara.' },
]
const SCALES = [
  { key: 'small', title: 'Pequeno', sample: 'A', sampleSize: '.8em' },
  { key: 'normal', title: 'Padrão', sample: 'A', sampleSize: '1em' },
  { key: 'large', title: 'Grande', sample: 'A', sampleSize: '1.25em' },
  { key: 'xlarge', title: 'Muito grande', sample: 'A', sampleSize: '1.5em' },
]
const ACCENTS = ['#D62728', '#E85D04', '#F4B400', '#2E9D50', '#00A6A6', '#1677D2', '#7B36C7', '#D83F87']
const AVATAR_COLORS = ['#3A3A3A', '#000080', '#0064A8', '#7A1F1F', '#006400', '#5A3D00', '#4B0082', '#1677D2']
const NAV = [
  { key: 'edit', label: 'Editar perfil', icon: '✎' },
  { key: 'customize', label: 'Personalização', icon: '◉' },
  { key: 'privacy', label: 'Privacidade', icon: '▣' },
  { key: 'account', label: 'Conta', icon: '⚙' },
]
const PAGE_COPY = {
  edit: ['Editar perfil', 'Atualize suas informações e como seu perfil aparece para outras pessoas.'],
  customize: ['Personalização', 'Escolha o tema do site, a aparência do perfil e o tamanho do texto.'],
  privacy: ['Privacidade', 'Controle quem pode ver seu perfil, listas, watchlist e avaliações.'],
  account: ['Conta', 'Gerencie os dados da conta, assinatura e ações administrativas.'],
}


export { THEMES, SCALES, NAV, PAGE_COPY, ACCENTS, AVATAR_COLORS }
