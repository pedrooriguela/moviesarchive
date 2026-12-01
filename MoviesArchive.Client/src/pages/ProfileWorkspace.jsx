import { useCallback, useEffect, useState } from 'react'
import DeleteAccountDialog from '../components/DeleteAccountDialog.jsx'
import Avatar from '../components/Avatar.jsx'
import FollowButton from '../components/social/FollowButton.jsx'
import useProfileMedia from '../hooks/useProfileMedia.js'
import useObjectUrl from '../hooks/useObjectUrl.js'
import { GENRES } from '../constants/genres.js'
import { authFetch, getMyPreferences, getMyProfile, removeMyProfileCover, removeMyProfilePhoto, saveMyAppearance, saveMyPreferences, updateMyProfile, uploadMyProfileCover, uploadMyProfilePhoto } from '../services/api.js'
import { acceptFollowRequest, blockUser, declineFollowRequest, getUserProfile, removeFollower, unblockUser } from '../services/social.js'
import { todayIso } from '../utils/dates.js'
import PublicProfileContent, { ListDetail } from './PublicProfileContent.jsx'
import { DEFAULT_PREFERENCES, THEMES, SCALES, NAV, PAGE_COPY, changeVisibility, getProfileState, choosePrivateSection } from './profileOptions.js'
import { EditProfile, Customize, Privacy, Account } from './ProfileSettings.jsx'
import './ProfileWorkspace.css'

function ProfileHeader({ profile, profileState, isOwner, onEdit, onRefresh, token, busy, onAction }) {
  const coverSrc = useProfileMedia(profile.coverUrl)
  const counters = [['reviewCount', 'Avaliações'], ['listCount', 'Listas públicas'], ['watchlistCount', 'Na watchlist'], ['followersCount', 'Seguidores'], ['followingCount', 'Seguindo']]
  return <section className="pw-public-hero" style={{ '--profile-accent': profile.profileAccentColor || '#D62728', '--profile-cover-x': `${profile.coverPositionX ?? 50}%`, '--profile-cover-y': `${profile.coverPositionY ?? 50}%`, ...(coverSrc ? { '--profile-cover': `url("${coverSrc}")` } : {}) }}>
    <div className="pw-public-cover" aria-hidden="true" />
    <div className="pw-hero-main">
      <Avatar name={profile.displayName || profile.name} photoUrl={profile.photoUrl} fallbackColor={profile.avatarBackgroundColor} size={120} />
      <div className="pw-hero-copy">
        <div className="pw-name-line"><h2>{profile.displayName || profile.name}</h2><span>@{profile.name}</span>{profile.joinedAt && <span className="pw-member-chip">Membro desde {new Intl.DateTimeFormat('pt-BR', { month: 'short', year: 'numeric' }).format(new Date(profile.joinedAt))}</span>}</div>
        {isOwner && profileState === 'particular' ? <span className="badge">Perfil particular</span> : profile.isPrivate && <span className="badge badge-private">Perfil privado</span>}{profile.followsMe && <span className="badge">Segue você</span>}
        {profile.bio && <p>{profile.bio}</p>}{profile.birthday && <small>Aniversário: {profile.birthday}</small>}
        {profile.favoriteGenres?.length > 0 && <div className="pw-genre-row"><strong>Gêneros favoritos</strong><div>{profile.favoriteGenres.map((genre) => <span key={genre}>{GENRES.find((item) => item.value === genre)?.label || genre}</span>)}</div></div>}
      </div>
      {isOwner ? <button type="button" className="pw-outline-button" onClick={onEdit}>Editar perfil</button> : !profile.blockedByMe && <div className="pw-social-actions">
        <FollowButton person={profile} token={token} onChange={onRefresh} onError={(message) => onAction(null, null, message)} />
        {profile.followsMe && <button type="button" className="pw-text-button" disabled={busy} onClick={() => onAction(() => removeFollower(profile.id, token), `Tirar ${profile.name} dos seus seguidores?`)}>Remover dos seguidores</button>}
        <button type="button" className="pw-text-button is-danger" disabled={busy} onClick={() => onAction(() => blockUser(profile.id, token), `Bloquear ${profile.name}? Vocês deixam de se seguir e de ver as avaliações e respostas um do outro.`)}>Bloquear</button>
      </div>}
    </div>
    {!profile.blockedByMe && <div className="pw-stats" aria-label="Estatísticas do perfil">{counters.filter(([key]) => profile[key] != null).map(([key, label]) => <div key={key}><b>{profile[key]}</b><span>{label}</span></div>)}</div>}
  </section>
}

function formSnapshot(account, preferences) {
  return JSON.stringify({ name: account?.name || '', displayName: preferences.displayName || '', bio: preferences.bio || '', genres: preferences.favoriteGenres || [], birthDate: account?.birthDate || '', avatarBackgroundColor: preferences.avatarBackgroundColor, coverPositionX: preferences.coverPositionX, coverPositionY: preferences.coverPositionY })
}
function appearanceMatches(requested, saved) {
  return ['avatarBackgroundColor', 'coverPositionX', 'coverPositionY'].every((field) => saved?.[field] != null && String(saved[field]).toLowerCase() === String(requested[field]).toLowerCase())
}

export default function ProfileWorkspace({ token, user, targetUserId, initialSection = 'public', viewerPreferences, backLabel = 'Voltar', onPreferencesChanged, onProfileUpdated, onBack, onOpenMySection, onOpenLists, onOpenHistory, onOpenCommunity, onOpenSubscription, onOpenAdmin, onLogout, onAccountDeleted, onOpenMovie }) {
  const profileId = targetUserId || user?.id
  const isOwner = String(profileId).toLowerCase() === String(user?.id).toLowerCase()
  const [section, setSection] = useState(initialSection)
  const [profile, setProfile] = useState(null)
  const [account, setAccount] = useState(null)
  const [preferences, setPreferences] = useState({ ...DEFAULT_PREFERENCES, ...(viewerPreferences || {}) })
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [contentVersion, setContentVersion] = useState(0)
  const [listDetails, setListDetails] = useState(null)
  const [deleteOpen, setDeleteOpen] = useState(false)
  const [name, setName] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [bio, setBio] = useState('')
  const [genres, setGenres] = useState([])
  const [birthDate, setBirthDate] = useState('')
  const [selectedPhoto, setSelectedPhoto] = useState(null)
  const [removePhoto, setRemovePhoto] = useState(false)
  const [selectedCover, setSelectedCover] = useState(null)
  const [removeCover, setRemoveCover] = useState(false)
  const photoPreview = useObjectUrl(selectedPhoto)
  const coverPreview = useObjectUrl(selectedCover)
  const [savedForm, setSavedForm] = useState('')
  useEffect(() => {
    if (section !== 'customize') return undefined
    const root = document.documentElement
    root.dataset.theme = preferences.themeKey || 'classic'; root.dataset.fontScale = preferences.fontScale || 'normal'
    return () => { root.dataset.theme = viewerPreferences?.themeKey || 'classic'; root.dataset.fontScale = viewerPreferences?.fontScale || 'normal' }
  }, [section, preferences.themeKey, preferences.fontScale, viewerPreferences?.themeKey, viewerPreferences?.fontScale])
  function fillForm(own, next) {
    setName(own.name || ''); setDisplayName(next.displayName || ''); setBio(next.bio || '')
    setGenres(next.favoriteGenres || []); setBirthDate(own.birthDate || ''); setSavedForm(formSnapshot(own, next))
  }
  useEffect(() => {
    let active = true
    Promise.all([getUserProfile(profileId), isOwner ? getMyProfile() : null, isOwner ? getMyPreferences() : null]).then(([shared, own, savedPreferences]) => {
      if (!active) return
      setProfile(shared)
      if (own) {
        const next = { ...DEFAULT_PREFERENCES, ...savedPreferences, applyPrivacyPreset: false }
        setAccount(own); setPreferences(next); fillForm(own, next); onPreferencesChanged?.(next)
      }
    }).catch((requestError) => { if (active) setError(requestError.message) }).finally(() => { if (active) setLoading(false) })
    return () => { active = false }
    // authFetch renews the session. Token renewal must not erase an unsaved form.
  }, [profileId, isOwner, onPreferencesChanged])
  const formState = JSON.stringify({ name, displayName, bio, genres, birthDate, avatarBackgroundColor: preferences.avatarBackgroundColor, coverPositionX: preferences.coverPositionX, coverPositionY: preferences.coverPositionY })
  const hasUnsavedChanges = formState !== savedForm || Boolean(selectedPhoto || selectedCover || removePhoto || removeCover)
  const sidePreferences = viewerPreferences || DEFAULT_PREFERENCES
  function navigate(nextSection) { setError(''); setNotice(''); if (!isOwner) { onOpenMySection?.(nextSection); return }; setSection(nextSection) }
  function changePref(field, value) { setPreferences((current) => changeVisibility(current, field, value)) }
  function selectPrivateSection(field) { setPreferences((current) => choosePrivateSection(current, field)) }
  function setGenre(value) { setGenres((current) => current.includes(value) ? current.filter((genre) => genre !== value) : current.length < 6 ? [...current, value] : current) }
  const refreshProfile = useCallback(async () => {
    setProfile(null); setListDetails(null); setLoading(true)
    setContentVersion((value) => value + 1)
    try { setProfile(await getUserProfile(profileId, token)) }
    finally { setLoading(false) }
  }, [profileId, token])
  async function runAction(action, confirmation, message) {
    if (!action) { setError(message || ''); return }
    if (confirmation && !window.confirm(confirmation)) return
    setBusy(true); setError(''); setNotice('')
    try { await action(); await refreshProfile() } catch (requestError) { setError(requestError.message) } finally { setBusy(false) }
  }
  async function persistPreferences(nextPreferences, message = 'Preferências salvas.') {
    setSaving(true); setError(''); setNotice('')
    try {
      await saveMyPreferences(token, nextPreferences)
      const [nextAccount, savedPreferences, nextProfile] = await Promise.all([getMyProfile(token), getMyPreferences(token), isOwner ? getUserProfile(profileId, token) : null])
      const confirmed = { ...DEFAULT_PREFERENCES, ...savedPreferences, applyPrivacyPreset: false }
      if (!appearanceMatches(nextPreferences, confirmed)) throw new Error('Não foi possível confirmar todas as preferências salvas. Recarregue a página e tente novamente.')
      setPreferences(confirmed); onPreferencesChanged?.(confirmed); onProfileUpdated?.(nextAccount)
      if (isOwner) {
        setAccount(nextAccount); setProfile(nextProfile); setListDetails(null); setContentVersion((value) => value + 1)
        setSavedForm((current) => {
          if (!current) return current
          return JSON.stringify({ ...JSON.parse(current), avatarBackgroundColor: confirmed.avatarBackgroundColor,
            coverPositionX: confirmed.coverPositionX, coverPositionY: confirmed.coverPositionY })
        })
      }
      setNotice(message)
    } catch (requestError) { setError(requestError.message) } finally { setSaving(false) }
  }
  async function quickPreference(field, value) {
    setSaving(true); setError(''); setNotice('')
    try {
      const confirmed = await saveMyAppearance(token, { [field]: value })
      setPreferences((current) => ({ ...current, [field]: confirmed[field] }))
      onPreferencesChanged?.(confirmed)
      setNotice('Aparência atualizada.')
    } catch (requestError) { setError(requestError.message) }
    finally { setSaving(false) }
  }
  async function saveProfile(event) {
    event.preventDefault(); setError(''); setNotice('')
    const cleanName = name.trim()
    if (!cleanName || cleanName.length > 50 || /^[^\s@]+@[^\s@]+\.[^\s@.]+$/.test(cleanName)) { setError('Informe um nome de usuário de até 50 caracteres, diferente de um endereço de e-mail.'); return }
    if (displayName.trim().length > 40 || bio.length > 500 || genres.length > 6) { setError('Confira os limites dos campos do perfil.'); return }
    if (birthDate && !account?.birthDate && (birthDate > todayIso() || birthDate < '1900-01-01')) { setError('Informe uma data de nascimento válida.'); return }
    setSaving(true)
    try {
      await updateMyProfile(token, { name: cleanName, birthDate: !account?.birthDate && birthDate ? birthDate : undefined })
      if (selectedPhoto) await uploadMyProfilePhoto(token, selectedPhoto); else if (removePhoto) await removeMyProfilePhoto(token)
      if (selectedCover) await uploadMyProfileCover(token, selectedCover); else if (removeCover) await removeMyProfileCover(token)
      const next = { ...preferences, displayName: displayName.trim(), bio: bio.trim(), favoriteGenres: genres }
      await saveMyPreferences(token, next)
      const [nextAccount, nextProfile, savedPreferences] = await Promise.all([getMyProfile(token), getUserProfile(profileId, token), getMyPreferences(token)])
      const confirmed = { ...DEFAULT_PREFERENCES, ...savedPreferences, applyPrivacyPreset: false }
      if (!appearanceMatches(next, confirmed)) throw new Error('Não foi possível confirmar todas as preferências salvas. Recarregue a página e tente novamente.')
      setAccount(nextAccount); setProfile(nextProfile); setPreferences(confirmed); fillForm(nextAccount, confirmed)
      setSelectedPhoto(null); setSelectedCover(null); setRemovePhoto(false); setRemoveCover(false); setListDetails(null); setContentVersion((value) => value + 1)
      onPreferencesChanged?.(confirmed); onProfileUpdated?.(nextAccount); setNotice('Perfil atualizado.')
    } catch (requestError) { setError(requestError.message) } finally { setSaving(false) }
  }
  function cancelEdit() {
    const saved = savedForm ? JSON.parse(savedForm) : {}
    setPreferences((current) => ({ ...current, avatarBackgroundColor: saved.avatarBackgroundColor || DEFAULT_PREFERENCES.avatarBackgroundColor, coverPositionX: saved.coverPositionX ?? 50, coverPositionY: saved.coverPositionY ?? 50 }))
    setName(saved.name || ''); setDisplayName(saved.displayName || ''); setBio(saved.bio || ''); setGenres(saved.genres || []); setBirthDate(saved.birthDate || '')
    setSelectedPhoto(null); setSelectedCover(null); setRemovePhoto(false); setRemoveCover(false); setError(''); setNotice('')
  }
  async function openList(id) { setError(''); setListDetails(null); try { setListDetails(await authFetch(`/api/lists/${id}`, token)) } catch (requestError) { setError(requestError.message) } }
  const pageTitle = PAGE_COPY[section]
  const resources = [
    { key: 'public', label: 'Perfil público', icon: '●', action: () => navigate('public') },
    { key: 'lists', label: 'Minhas listas', icon: '▤', action: onOpenLists },
    { key: 'history', label: 'Meu histórico', icon: '◷', action: onOpenHistory },
    { key: 'community', label: 'Comunidade', icon: '♧', action: onOpenCommunity },
    { key: 'subscription', label: 'Assinatura', icon: '◇', action: onOpenSubscription },
  ]
  return <div className="pw-layout">
    <aside className="pw-sidebar">
      <button type="button" className="pw-back" onClick={onBack}>← {backLabel}</button>
      <section className="pw-sidebar-section"><h2>Meus Recursos</h2><nav className="pw-navigation" aria-label="Meus recursos">{resources.map((item) => <button type="button" key={item.key} className={isOwner && item.key === 'public' && section === 'public' ? 'is-current' : ''} aria-current={isOwner && item.key === 'public' && section === 'public' ? 'page' : undefined} onClick={item.action}><span aria-hidden="true">{item.icon}</span>{item.label}</button>)}</nav></section>
      <section className="pw-sidebar-section"><h2>Meu Perfil</h2><nav className="pw-navigation" aria-label="Opções do meu perfil">{NAV.map((item) => <button type="button" key={item.key} className={isOwner && section === item.key ? 'is-current' : ''} onClick={() => navigate(item.key)} aria-current={isOwner && section === item.key ? 'page' : undefined}><span aria-hidden="true">{item.icon}</span>{item.label}</button>)}</nav></section>
      <div className="pw-quick-settings"><h3>Acessibilidade</h3><label htmlFor="pw-side-theme">Tema do site</label><select id="pw-side-theme" value={sidePreferences.themeKey || 'classic'} disabled={!viewerPreferences || saving || loading} onChange={(event) => quickPreference('themeKey', event.target.value)}>{THEMES.map((theme) => <option key={theme.key} value={theme.key}>{theme.title}</option>)}</select><span className="pw-quick-label">Tamanho do texto</span><div className="pw-quick-scales">{SCALES.map((scale) => <button type="button" key={scale.key} aria-label={`Tamanho ${scale.title}`} aria-pressed={sidePreferences.fontScale === scale.key} disabled={!viewerPreferences || saving || loading} onClick={() => quickPreference('fontScale', scale.key)}><span style={{ fontSize: scale.sampleSize }}>{scale.sample}</span></button>)}</div></div>
    </aside>
    <main className="pw-main">
      {(error || notice) && <div className={`pw-alert ${error ? 'is-error' : 'is-success'}`} role={error ? 'alert' : 'status'}>{error || notice}</div>}
      {loading ? <div className="pw-panel" role="status">Carregando perfil…</div> : !profile ? <div className="pw-panel" role="alert"><p>Não foi possível carregar este perfil.</p><button type="button" className="pw-outline-button" disabled={busy} onClick={() => runAction(async () => {})}>Tentar novamente</button></div> : section === 'public' ? <>
        <ProfileHeader profile={profile} profileState={getProfileState(viewerPreferences || preferences)} isOwner={isOwner} onEdit={() => navigate('edit')} onRefresh={() => runAction(async () => {})} token={token} busy={busy} onAction={runAction} />
        {profile.blockedByMe ? <section className="pw-panel"><p>Você bloqueou {profile.name}. Vocês não podem se seguir nem ver as avaliações e respostas um do outro.</p><button type="button" className="pw-outline-button" disabled={busy} onClick={() => runAction(() => unblockUser(profileId, token))}>Desbloquear</button></section> : <>
          {!isOwner && profile.hasRequestedToFollowMe && <section className="pw-panel pw-request"><p>{profile.name} pediu para seguir você.</p><div className="pw-social-actions"><button type="button" className="pw-primary-button" disabled={busy} onClick={() => runAction(() => acceptFollowRequest(profileId, token))}>Aprovar</button><button type="button" className="pw-outline-button" disabled={busy} onClick={() => runAction(() => declineFollowRequest(profileId, token))}>Recusar</button></div></section>}
          <PublicProfileContent key={`${profileId}-${contentVersion}`} profile={profile} token={token} user={user} isOwner={isOwner} onOpenMovie={onOpenMovie} onOpenList={openList} />
        </>}
        {listDetails && <ListDetail details={listDetails} onClose={() => setListDetails(null)} onOpenMovie={onOpenMovie} />}
      </> : !isOwner ? <section className="pw-panel"><p>Abra seu próprio perfil para alterar estas configurações.</p></section> : <>
        <header className="pw-page-header"><span aria-hidden="true">{section === 'edit' ? '✎' : section === 'customize' ? '◉' : section === 'privacy' ? '▣' : '⚙'}</span><div><h1>{pageTitle?.[0]}</h1><p>{pageTitle?.[1]}</p></div></header>
        {section === 'edit' && <EditProfile account={account} profile={{ ...profile, photoUrl: account?.photoUrl || profile.photoUrl, coverUrl: account?.coverUrl || profile.coverUrl }} preferences={preferences} onPreferenceChange={changePref} name={name} setName={setName} displayName={displayName} setDisplayName={setDisplayName} bio={bio} setBio={setBio} genres={genres} setGenre={setGenre} birthDate={birthDate} setBirthDate={setBirthDate} photoPreview={photoPreview} coverPreview={coverPreview} selectedPhoto={selectedPhoto} setSelectedPhoto={setSelectedPhoto} selectedCover={selectedCover} setSelectedCover={setSelectedCover} removePhoto={removePhoto} setRemovePhoto={setRemovePhoto} removeCover={removeCover} setRemoveCover={setRemoveCover} saving={saving} dirty={hasUnsavedChanges} onSave={saveProfile} onCancel={cancelEdit} />}
        {section === 'customize' && <Customize preferences={preferences} onChange={changePref} saving={saving} onSave={() => persistPreferences(preferences)} onReset={() => setPreferences((current) => ({ ...current, themeKey: 'classic', fontScale: 'normal', profileAccentColor: '#D62728', showListCovers: true, showWatchlistPreview: true }))} profile={profile} />}
        {section === 'privacy' && <Privacy preferences={preferences} onChange={changePref} onChoosePrivateSection={selectPrivateSection} saving={saving} onSave={() => persistPreferences(preferences)} onOpenLists={onOpenLists} />}
        {section === 'account' && <Account account={account} isAdmin={user?.isAdmin} onOpenEdit={() => navigate('edit')} onOpenLists={onOpenLists} onOpenHistory={onOpenHistory} onOpenUsers={onOpenCommunity} onOpenSubscription={onOpenSubscription} onOpenAdmin={onOpenAdmin} onLogout={onLogout} onDelete={() => setDeleteOpen(true)} />}
      </>}
    </main>
    {deleteOpen && <DeleteAccountDialog token={token} onClose={() => setDeleteOpen(false)} onDeleted={onAccountDeleted} />}
  </div>
}
