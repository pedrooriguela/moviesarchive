import { useCallback, useEffect, useRef, useState } from 'react'
import Dialog from './Dialog.jsx'
import { PROFILE_AVATARS, PROFILE_COVERS } from '../constants/profileMedia.js'
import { loadPresetProfileImage, validateProfileImage } from '../utils/profileMediaFiles.js'
import './ProfileMediaPicker.css'

export default function ProfileMediaPicker({ kind, onClose, onSelect }) {
  const isCover = kind === 'cover'
  const options = isCover ? PROFILE_COVERS : PROFILE_AVATARS
  const [selectedId, setSelectedId] = useState(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const contentRef = useRef(null)
  const fileInputRef = useRef(null)
  const requestRef = useRef(null)
  const mountedRef = useRef(true)
  const selected = options.find((option) => option.id === selectedId)

  const close = useCallback(() => {
    mountedRef.current = false
    requestRef.current?.abort()
    onClose()
  }, [onClose])

  useEffect(() => {
    mountedRef.current = true
    const previousFocus = document.activeElement
    const dialog = contentRef.current.closest('[role="dialog"]')
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    function focusableElements() {
      return [...dialog.querySelectorAll('button:not(:disabled), a[href], input:not(:disabled), [tabindex="0"]')]
        .filter((element) => element.getClientRects().length > 0)
    }
    function trapFocus(event) {
      if (event.key !== 'Tab') return
      const elements = focusableElements()
      const first = elements[0]
      const last = elements.at(-1)
      if (!first) return
      if (event.shiftKey && (document.activeElement === first || !dialog.contains(document.activeElement))) {
        event.preventDefault()
        last.focus()
      } else if (!event.shiftKey && (document.activeElement === last || !dialog.contains(document.activeElement))) {
        event.preventDefault()
        first.focus()
      }
    }
    dialog.addEventListener('keydown', trapFocus)
    focusableElements()[0]?.focus()
    return () => {
      mountedRef.current = false
      requestRef.current?.abort()
      dialog.removeEventListener('keydown', trapFocus)
      document.body.style.overflow = previousOverflow
      if (previousFocus?.isConnected) previousFocus.focus()
    }
  }, [])

  function selectFile(event) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file || !mountedRef.current) return
    const validationError = validateProfileImage(file, kind)
    if (validationError) { setError(validationError); return }
    onSelect(file)
  }

  async function applySelection() {
    if (!selected || loading) return
    const controller = new AbortController()
    requestRef.current = controller
    setLoading(true)
    setError('')
    try {
      const file = await loadPresetProfileImage(selected, kind, { signal: controller.signal })
      if (mountedRef.current && !controller.signal.aborted) onSelect(file)
    } catch (requestError) {
      if (mountedRef.current && !controller.signal.aborted) setError(requestError.message)
    } finally {
      if (mountedRef.current && !controller.signal.aborted) setLoading(false)
    }
  }

  return <Dialog title={isCover ? 'Escolher capa' : 'Escolher foto do perfil'} onClose={close} className="profile-media-dialog">
    <div ref={contentRef} className={`profile-media-picker ${isCover ? 'is-cover' : 'is-photo'}`}>
      <p className="profile-media-lead">Escolha uma imagem da galeria ou envie a sua. Depois, confirme em “Salvar alterações” no perfil.</p>
      <div className="profile-media-upload">
        <button type="button" className="pw-outline-button" disabled={loading} onClick={() => fileInputRef.current.click()}>Enviar meu arquivo</button>
        <input ref={fileInputRef} type="file" accept="image/jpeg,image/png,image/webp" aria-label={isCover ? 'Enviar arquivo de capa' : 'Enviar arquivo de foto'} onChange={selectFile} hidden disabled={loading} />
        <small>JPEG, PNG ou WebP · até {isCover ? '512 KB' : '5 MB'}</small>
      </div>
      <h3>{isCover ? 'Capas de filmes' : 'Atores e personagens'}</h3>
      <div className="profile-media-grid" role="group" aria-label={isCover ? 'Opções de capas de filmes' : 'Opções de fotos de perfil'}>
        {options.map((option) => <button type="button" className="profile-media-option" key={option.id} aria-pressed={selectedId === option.id} disabled={loading} onClick={() => { setSelectedId(option.id); setError('') }}>
          <img src={option.src} alt="" loading="lazy" />
          <span>{option.title}</span>
          {selectedId === option.id && <span className="profile-media-check" aria-hidden="true">✓</span>}
        </button>)}
      </div>
      {selected && <section className="profile-media-selection" aria-label="Prévia da imagem selecionada">
        <img src={selected.src} alt={`Prévia: ${selected.title}`} />
        <div><strong>{selected.title}</strong><small>{selected.credit} · <a href={selected.sourceUrl} target="_blank" rel="noreferrer">Fonte e licença</a></small></div>
      </section>}
      {error && <p className="profile-media-error" role="alert">{error}</p>}
      {loading && <p role="status">Carregando imagem…</p>}
      <div className="profile-media-actions">
        <button type="button" className="pw-outline-button" onClick={close}>Cancelar</button>
        <button type="button" className="pw-primary-button" disabled={!selected || loading} onClick={applySelection}>{loading ? 'Carregando…' : isCover ? 'Usar esta capa' : 'Usar esta foto'}</button>
      </div>
    </div>
  </Dialog>
}
