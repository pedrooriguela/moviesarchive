import { useState } from 'react'
import Avatar from '../components/Avatar.jsx'
import Dialog from '../components/Dialog.jsx'
import { GENRES } from '../constants/genres.js'
import useProfileMedia from '../hooks/useProfileMedia.js'
import { formatDate, todayIso } from '../utils/dates.js'
import './ProfileWorkspace.css'

import { THEMES, SCALES, ACCENTS, AVATAR_COLORS, getProfileState, sectionVisibilityOptions, requiresPrivateSectionChoice } from './profileOptions.js'

function Toggle({ checked, onChange, label, disabled = false }) {
  return <label className="pw-toggle"><span>{label}</span><input type="checkbox" checked={Boolean(checked)} disabled={disabled} onChange={(event) => onChange(event.target.checked)} /><span className="pw-toggle-track" aria-hidden="true" /></label>
}

function ThemeSample({ theme }) {
  return <div className="pw-theme-sample" data-theme={theme.key} aria-hidden="true">
    <div className="pw-sample-header"><span>◉ Movies Archive</span><i /><b /></div>
    <div className="pw-sample-body"><div className="pw-sample-side"><i /><i /><i /></div><div className="pw-sample-main"><b /><i /><i /><i /></div></div>
  </div>
}

function EditProfile(props) {
  const { account, profile, preferences, onPreferenceChange, name, setName, displayName, setDisplayName, bio, setBio, genres, setGenre, birthDate, setBirthDate, photoPreview, coverPreview, selectedPhoto, setSelectedPhoto, selectedCover, setSelectedCover, removePhoto, setRemovePhoto, removeCover, setRemoveCover, saving, dirty, onSave, onCancel } = props
  const coverSrc = useProfileMedia(coverPreview || (removeCover ? null : profile.coverUrl))
  function acceptImage(file, kind) {
    const max = kind === 'photo' ? 5 * 1024 * 1024 : 512 * 1024
    const label = kind === 'photo' ? 'foto' : 'capa'
    if (file && (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type) || file.size > max)) {
      window.alert(`A ${label} deve ser JPEG, PNG ou WebP e ter no máximo ${kind === 'photo' ? '5 MB' : '512 KB'}.`)
      return null
    }
    return file
  }
  return <form className="pw-edit-grid" onSubmit={onSave}>
    <section className="pw-panel pw-banner-editor"><div className="pw-section-heading"><h2>Capa do perfil</h2><small>JPEG, PNG ou WebP · até 512 KB</small></div>
      <div className="pw-cover-preview" style={coverSrc ? { backgroundImage: `linear-gradient(90deg,#1008,#1002),url("${coverSrc}")`, backgroundPosition: `center, ${preferences.coverPositionX ?? 50}% ${preferences.coverPositionY ?? 50}%` } : undefined}>
        {!coverSrc && <span>Prévia da capa Movies Archive</span>}
        <label className="pw-outline-button">Alterar capa<input type="file" accept="image/jpeg,image/png,image/webp" onChange={(event) => { const file = acceptImage(event.target.files?.[0], 'cover'); if (file) { setSelectedCover(file); setRemoveCover(false) } }} /></label>
        {(profile.coverUrl || selectedCover) && <button type="button" className="pw-outline-button" onClick={() => { setSelectedCover(null); setRemoveCover(true) }}>Remover capa</button>}
      </div>
      {!removeCover && (coverPreview || profile.coverUrl) && <div className="pw-cover-position-controls">
        <label>Enquadramento horizontal <span>{preferences.coverPositionX ?? 50}%</span><input type="range" min="0" max="100" value={preferences.coverPositionX ?? 50} onChange={(event) => onPreferenceChange('coverPositionX', Number(event.target.value))} /></label>
        <label>Enquadramento vertical <span>{preferences.coverPositionY ?? 50}%</span><input type="range" min="0" max="100" value={preferences.coverPositionY ?? 50} onChange={(event) => onPreferenceChange('coverPositionY', Number(event.target.value))} /></label>
      </div>}
    </section>
    <section className="pw-panel pw-edit-fields">
      <div className="pw-avatar-editor"><h2>Foto do perfil</h2><Avatar name={displayName || name} photoUrl={photoPreview || (removePhoto ? null : profile.photoUrl)} fallbackColor={preferences.avatarBackgroundColor} size={112} />
        <fieldset className="pw-avatar-colors"><legend>Cor quando sem foto</legend><div>{AVATAR_COLORS.map((color) => <button type="button" key={color} style={{ backgroundColor: color }} aria-label={`Escolher cor ${color}`} aria-pressed={preferences.avatarBackgroundColor === color} onClick={() => onPreferenceChange('avatarBackgroundColor', color)} />)}</div></fieldset>
        <label className="pw-outline-button">Alterar foto<input type="file" accept="image/jpeg,image/png,image/webp" onChange={(event) => { const file = acceptImage(event.target.files?.[0], 'photo'); if (file) { setSelectedPhoto(file); setRemovePhoto(false) } }} /></label>
        {(profile.photoUrl || selectedPhoto) && <button type="button" className="pw-text-button" onClick={() => { setSelectedPhoto(null); setRemovePhoto(true) }}>Remover foto atual</button>}
      </div>
      <div className="pw-field-stack">
        <label>Nome de exibição<input maxLength={40} value={displayName} onChange={(event) => setDisplayName(event.target.value)} placeholder={name} /><small>{displayName.length}/40</small></label>
        <label>Nome de usuário<input autoComplete="username" maxLength={50} required value={name} onChange={(event) => setName(event.target.value)} /><small>{name.length}/50 · usado no link do perfil</small></label>
        <label>Biografia<textarea maxLength={500} rows={4} value={bio} onChange={(event) => setBio(event.target.value)} /><small>{bio.length}/500</small></label>
        <label>Data de nascimento{account?.birthDate ? <input value={formatDate(account.birthDate)} readOnly /> : <input type="date" min="1900-01-01" max={todayIso()} value={birthDate} onChange={(event) => setBirthDate(event.target.value)} />}<small>{account?.birthDate ? 'Esta data não pode ser alterada.' : 'Opcional. Necessária para contratar um plano e não pode ser alterada depois.'}</small></label>
      </div>
      <fieldset className="pw-genre-fieldset"><legend>Gêneros favoritos <small>(até 6)</small></legend><div className="pw-genre-pills">{GENRES.map((genre) => <button type="button" key={genre.value} aria-pressed={genres.includes(genre.value)} onClick={() => setGenre(genre.value)}>{genre.label}</button>)}</div></fieldset>
    </section>
    <section className="pw-panel pw-live-preview"><h2>Prévia do perfil público</h2><div className="pw-mini-profile" style={{ '--profile-accent': preferences.profileAccentColor }}><Avatar name={displayName || name} photoUrl={photoPreview || (removePhoto ? null : profile.photoUrl)} fallbackColor={preferences.avatarBackgroundColor} size={62} /><div><strong>{displayName.trim() || name || 'Seu nome'}</strong><small>@{name || 'usuario'}</small><p>{bio || 'Sua biografia será exibida aqui.'}</p></div></div><p className="pw-hint">Seu e-mail permanece privado.</p></section>
    <div className="pw-form-actions"><button type="button" className="pw-outline-button" onClick={onCancel} disabled={saving}>Cancelar</button><span className="pw-unsaved-indicator" aria-live="polite">{dirty ? 'Alterações não salvas' : 'Todas as alterações estão salvas'}</span><button type="submit" className="pw-primary-button" disabled={saving || !dirty}>{saving ? 'Salvando…' : 'Salvar alterações'}</button></div>
  </form>
}

function Customize({ preferences, onChange, saving, onSave, onReset, profile }) {
  return <fieldset className="pw-customize-stack pw-customize-controls" disabled={saving}>
    <legend className="sr-only">Personalização</legend>
    <section className="pw-panel"><div className="pw-section-heading"><div><h2>Tema do site</h2><p>O tema é pessoal e muda a interface inteira neste dispositivo e na sua conta.</p></div></div>
      <div className="pw-theme-grid">{THEMES.map((theme) => <button type="button" key={theme.key} className={`pw-theme-option ${preferences.themeKey === theme.key ? 'is-selected' : ''}`} aria-pressed={preferences.themeKey === theme.key} onClick={() => onChange('themeKey', theme.key)}><span className="pw-theme-title"><i />{theme.title}</span><ThemeSample theme={theme} /><small>{theme.text}</small></button>)}</div>
    </section>
    <section className="pw-panel pw-customize-preview-grid"><div><h2>Aparência do perfil</h2><p>Essa cor aparece no seu perfil público e não altera o tema de quem visita.</p>
      <fieldset className="pw-color-fieldset"><legend>Cor de destaque</legend><div className="pw-color-options">{ACCENTS.map((color) => <button type="button" key={color} style={{ backgroundColor: color }} aria-label={`Cor ${color}`} aria-pressed={preferences.profileAccentColor === color} onClick={() => onChange('profileAccentColor', color)}>{preferences.profileAccentColor === color ? '✓' : ''}</button>)}</div></fieldset>
      <Toggle checked={preferences.showListCovers} onChange={(value) => onChange('showListCovers', value)} label="Exibir capas nas listas públicas" />
      <Toggle checked={preferences.showWatchlistPreview} onChange={(value) => onChange('showWatchlistPreview', value)} label="Mostrar prévia da watchlist" />
      </div><div className="pw-profile-preview"><h3>Prévia do perfil público</h3><div className="pw-preview-hero" style={{ '--profile-accent': preferences.profileAccentColor }}><Avatar name={preferences.displayName || userDisplayName(profile)} photoUrl={profile.photoUrl} fallbackColor={preferences.avatarBackgroundColor} size={58} /><div><b>{preferences.displayName || userDisplayName(profile)}</b><small>Perfil público</small></div></div><div className="pw-preview-stats"><b>★ Avaliações</b><b>▤ Listas</b><b>♧ Seguidores</b></div></div></section>
    <section className="pw-panel pw-font-preview"><div><h2>Acessibilidade</h2><p>A escala de texto se aplica à aplicação inteira.</p><div className="pw-scale-grid">{SCALES.map((scale) => <button type="button" key={scale.key} className={preferences.fontScale === scale.key ? 'is-selected' : ''} aria-pressed={preferences.fontScale === scale.key} onClick={() => onChange('fontScale', scale.key)}><b>{scale.sample}</b><span>{scale.title}</span></button>)}</div></div><div className="pw-font-sample" data-font-scale={preferences.fontScale}><strong>Movies Archive</strong><p>Texto de exemplo com o tamanho selecionado.</p><button type="button">Botão de exemplo</button></div></section>
    <div className="pw-form-actions"><button type="button" className="pw-outline-button" onClick={onReset} disabled={saving}>↻ Restaurar padrões</button><button type="button" className="pw-primary-button" onClick={onSave} disabled={saving}>{saving ? 'Salvando…' : 'Salvar alterações'}</button></div>
  </fieldset>
}

function userDisplayName(profile) { return profile?.displayName || profile?.name || 'Meu perfil' }

const PRIVACY_SECTIONS = [
  ['photoVisibility', 'Foto do perfil', 'Quem pode ver sua foto.'],
  ['coverVisibility', 'Capa do perfil', 'Quem pode ver sua capa.'],
  ['bioVisibility', 'Biografia', 'Quem pode ler sua biografia.'],
  ['genresVisibility', 'Gêneros favoritos', 'Quem pode ver seus gêneros favoritos.'],
  ['birthdayVisibility', 'Aniversário', 'Mostra apenas dia e mês. A data completa permanece particular.'],
  ['reviewsVisibility', 'Avaliações e resenhas', 'Controla a exibição das avaliações no seu perfil.'],
  ['listsVisibility', 'Listas públicas', 'Só as listas marcadas individualmente como públicas podem ser vistas por outras pessoas.'],
  ['watchlistVisibility', 'Watchlist', 'Para outras pessoas verem, a watchlist também precisa estar marcada como pública em Minhas listas.'],
  ['connectionsVisibility', 'Seguidores, seguindo e membro desde', 'Controla as duas abas e a data de entrada. As quantidades só são ocultadas em Particular.'],
  ['activityVisibility', 'Atividade', 'Avaliações e criação de listas recentes, respeitando também a privacidade de cada conteúdo.'],
]
function Privacy({ preferences, onChange, onChoosePrivateSection, saving, onSave, onOpenLists }) {
  const [choosingSection, setChoosingSection] = useState(false)
  const [selectedSection, setSelectedSection] = useState('')
  const state = getProfileState(preferences)
  const labels = { public: 'Público', private: 'Privado', particular: 'Particular' }
  function changeMode(mode) {
    if (mode === 'private' && requiresPrivateSectionChoice(preferences)) {
      setSelectedSection(''); setChoosingSection(true)
      return
    }
    onChange('isPrivate', mode === 'private')
  }
  function confirmSection(event) {
    event.preventDefault()
    if (!selectedSection || preferences[selectedSection] !== 'public' || saving) return
    onChoosePrivateSection(selectedSection)
    setChoosingSection(false)
  }
  return <div className="pw-privacy-stack">
    <section className="pw-panel pw-privacy-row"><div><h2>Visibilidade do perfil</h2><p>Se alguma seção estiver Privada, seguir seu perfil exige aprovação. Nos perfis Público e Particular, seguir é imediato. Ao trocar este seletor, as seções voltam ao padrão escolhido; as Particulares são preservadas.</p></div><select aria-label="Visibilidade geral do perfil" aria-describedby={state === 'particular' ? 'pw-particular-note' : undefined} value={state} disabled={saving || state === 'particular'} onChange={(event) => changeMode(event.target.value)}><option value="public">Público</option><option value="private">Privado</option>{state === 'particular' && <option value="particular">Particular</option>}</select></section>
    {state === 'particular' && <aside id="pw-particular-note" className="pw-privacy-note" role="status">Seu perfil está Particular porque todas as seções estão Particulares. Para mudar esse estado, altere a visibilidade de pelo menos uma seção para Público ou Privado.</aside>}
    <section className="pw-panel pw-privacy-legend">
      <h2>Quem pode ver</h2>
      <dl className="pw-privacy-definitions">
        <div><dt>Público</dt><dd>Todos os usuários logados.</dd></div>
        <div><dt>Privado</dt><dd>Você e seus seguidores aprovados.</dd></div>
        <div><dt>Particular</dt><dd>Somente você.</dd></div>
      </dl>
      <p>Uma seção Privada mostra “Conteúdo Privado” a quem não tem acesso. Uma seção Particular aparece vazia para outras pessoas.</p>
    </section>
    {PRIVACY_SECTIONS.map(([field, title, description]) => <section className="pw-panel pw-privacy-row" key={field}><div><h2>{title}</h2><p>{description}</p></div><label className="pw-visibility-select"><span className="sr-only">Visibilidade: {title}</span><select aria-label={`Visibilidade: ${title}`} value={preferences[field]} disabled={saving} onChange={(event) => onChange(field, event.target.value)}>{sectionVisibilityOptions(preferences).map((level) => <option key={level} value={level}>{labels[level]}</option>)}</select></label></section>)}
    <aside className="pw-privacy-note"><strong>Listas e watchlist</strong><span>Listas que não estiverem marcadas como públicas permanecem particulares.</span><button type="button" className="pw-text-button" onClick={onOpenLists}>Abrir Minhas listas →</button></aside>
    <div className="pw-form-actions"><span /><button type="button" className="pw-primary-button" disabled={saving} onClick={onSave}>{saving ? 'Salvando…' : 'Salvar alterações'}</button></div>
    {choosingSection && <Dialog title="Tornar perfil Privado" onClose={() => setChoosingSection(false)}>
      <form onSubmit={confirmSection}>
        <label htmlFor="pw-private-section">Escolha uma seção Pública para tornar Privada.</label>
        <select id="pw-private-section" value={selectedSection} required onChange={(event) => setSelectedSection(event.target.value)}>
          <option value="" disabled>Selecione uma seção</option>
          {PRIVACY_SECTIONS.filter(([field]) => preferences[field] === 'public').map(([field, title]) => <option key={field} value={field}>{title}</option>)}
        </select>
        <div className="pw-form-actions">
          <button type="button" className="pw-outline-button" onClick={() => setChoosingSection(false)}>Cancelar</button>
          <button type="submit" className="pw-primary-button" disabled={!selectedSection || saving}>Confirmar</button>
        </div>
      </form>
    </Dialog>}
  </div>
}

function Account({ account, isAdmin, onOpenEdit, onOpenLists, onOpenHistory, onOpenUsers, onOpenSubscription, onOpenAdmin, onLogout, onDelete }) {
  const shortcuts = [
    ['Minhas listas', 'Listas e watchlist', onOpenLists], ['Meu histórico', 'Filmes assistidos', onOpenHistory],
    ['Comunidade', 'Pessoas e solicitações', onOpenUsers], ['Assinatura', 'Plano e integrantes', onOpenSubscription],
    ...(isAdmin ? [['Administração', 'Catálogo e estatísticas', onOpenAdmin]] : []),
  ]
  return <div className="pw-account-grid">
    <section className="pw-panel"><div className="pw-section-heading"><h2>Dados da conta</h2><button type="button" className="pw-text-button" onClick={onOpenEdit}>Editar perfil →</button></div><dl className="pw-account-details"><dt>Nome de usuário</dt><dd>{account?.name || '—'}</dd><dt>E-mail</dt><dd>{account?.email || '—'}</dd><dt>Data de nascimento</dt><dd>{account?.birthDate ? formatDate(account.birthDate) : 'Não informada'}</dd></dl></section>
    <section className="pw-panel"><h2>Assinatura</h2><p>Consulte seu plano, integrantes e convites na área de assinatura existente.</p><button type="button" className="pw-primary-button" onClick={onOpenSubscription}>Ver assinatura</button></section>
    <section className="pw-panel"><h2>Segurança</h2><p>Use a recuperação de senha na tela de acesso quando precisar criar uma nova senha.</p><button type="button" className="pw-outline-button" onClick={onLogout}>Encerrar sessão atual</button></section>
    <section className="pw-panel"><h2>Notificações</h2><p>Acompanhe pedidos para seguir, respostas, curtidas e convites no sino do cabeçalho.</p></section>
    <section className="pw-panel pw-account-shortcuts"><h2>Seus recursos</h2><div>{shortcuts.map(([title, hint, action]) => <button type="button" key={title} onClick={action}><strong>{title}</strong><small>{hint}</small></button>)}</div></section>
    <section className="pw-panel pw-danger-zone"><h2>Zona de perigo</h2><p>A exclusão continua exigindo sua senha e permite escolher o destino do conteúdo.</p><button type="button" className="pw-danger-button" onClick={onDelete}>Excluir conta…</button></section>
  </div>
}

export { EditProfile, Customize, Privacy, Account }
