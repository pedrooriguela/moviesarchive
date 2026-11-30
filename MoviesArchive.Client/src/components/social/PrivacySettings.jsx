import { useState } from 'react'
import { setProfilePrivacy } from '../../services/social.js'

const OPTIONS = [
  {
    value: false,
    label: 'Público',
    hint: 'Qualquer pessoa vê suas avaliações, suas listas públicas e quem você segue, e pode seguir você na hora.',
  },
  {
    value: true,
    label: 'Privado',
    hint: 'Só seguidores que você aprovar veem tudo isso. Os outros veem só seu nome, sua foto e os números.',
  },
]

// Quem vê o perfil. Salva ao escolher: é uma decisão de um clique, sem botão "Salvar".
export default function PrivacySettings({ token, isPrivate, onChange, onViewProfile }) {
  const [saving, setSaving] = useState(false)
  const [message, setMessage] = useState({ type: '', text: '' })

  async function choose(value) {
    if (value === isPrivate || saving) return
    setSaving(true)
    setMessage({ type: '', text: '' })
    try {
      await setProfilePrivacy(value, token)
      onChange(value)
      setMessage({
        type: 'success',
        text: value
          ? 'Perfil privado. Quem quiser seguir você vai mandar um pedido.'
          : 'Perfil público. Pedidos que estavam esperando foram aceitos.',
      })
    } catch (requestError) {
      setMessage({ type: 'error', text: requestError.message })
    } finally {
      setSaving(false)
    }
  }

  return (
    <fieldset className="privacy-settings" disabled={saving}>
      <legend>Quem vê meu perfil</legend>
      {OPTIONS.map((option) => (
        <label key={option.label} className="privacy-option">
          <input
            type="radio"
            name="profile-privacy"
            checked={option.value === Boolean(isPrivate)}
            onChange={() => choose(option.value)}
          />
          <span>
            <strong>{option.label}</strong>
            <span className="field-hint">{option.hint}</span>
          </span>
        </label>
      ))}
      <p className="privacy-footnote">
        Suas avaliações continuam aparecendo na página de cada filme, porque fazem parte da conversa sobre ele.
      </p>
      {message.text && (
        <p className={message.type === 'error' ? 'privacy-message is-error' : 'privacy-message'} role="status">
          {message.text}
        </p>
      )}
      <button type="button" className="link-button" onClick={onViewProfile}>
        Ver meu perfil como os outros veem
      </button>
    </fieldset>
  )
}
