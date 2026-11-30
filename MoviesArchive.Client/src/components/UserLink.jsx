import { useContext } from 'react'
import { OpenUserContext } from './userLinkContext.js'
import { REMOVED_USER_NAME } from '../services/social.js'

// Nome de uma pessoa que abre o perfil dela. Conta removida (ou sem como abrir) vira texto comum.
export default function UserLink({ userId, name, className = '' }) {
  const openUser = useContext(OpenUserContext)
  const classes = `user-link ${className}`.trim()

  if (!openUser || !userId || !name || name === REMOVED_USER_NAME) {
    return <span className={className || undefined}>{name || REMOVED_USER_NAME}</span>
  }

  return (
    <button type="button" className={classes} onClick={() => openUser(userId)} title={`Ver o perfil de ${name}`}>
      {name}
    </button>
  )
}
