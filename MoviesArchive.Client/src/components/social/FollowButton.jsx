import { useState } from 'react'
import { followUser, unfollowUser } from '../../services/social.js'

// Botão de seguir. O texto diz o que o clique faz:
//   não segue → "Seguir" (perfil público) ou "Pedir para seguir" (privado)
//   pedido esperando → "Cancelar pedido"
//   segue → "Deixar de seguir"
// onChange(state) recebe o FollowStateDto da API; onError(mensagem) mostra o erro na tela de quem usa.
export default function FollowButton({ person, token, onChange, onError, small = false }) {
  const [busy, setBusy] = useState(false)
  const size = small ? ' btn-small' : ''

  async function run(action) {
    setBusy(true)
    onError?.('')
    try {
      onChange(await action(person.id, token))
    } catch (requestError) {
      onError?.(requestError.message)
    } finally {
      setBusy(false)
    }
  }

  function unfollow() {
    // Recuperar acesso às seções Privadas exige um novo pedido aprovado.
    if (person.isPrivate && !window.confirm(`Deixar de seguir ${person.name}? Para ver as seções privadas de novo, você terá que pedir para seguir.`)) {
      return
    }
    run(unfollowUser)
  }

  if (person.followStatus === 'Following') {
    return (
      <button type="button" className={`btn-secondary${size}`} onClick={unfollow} disabled={busy}>
        {busy ? 'Aguarde…' : 'Deixar de seguir'}
      </button>
    )
  }

  if (person.followStatus === 'Requested') {
    return (
      <button type="button" className={`btn-secondary${size}`} onClick={() => run(unfollowUser)} disabled={busy}>
        {busy ? 'Aguarde…' : 'Cancelar pedido'}
      </button>
    )
  }

  return (
    <button type="button" className={`btn-primary${size}`} onClick={() => run(followUser)} disabled={busy}>
      {busy ? 'Aguarde…' : person.isPrivate ? 'Pedir para seguir' : 'Seguir'}
    </button>
  )
}
