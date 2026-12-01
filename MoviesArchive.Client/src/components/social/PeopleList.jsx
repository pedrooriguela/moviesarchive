import { useCallback, useEffect, useState } from 'react'
import Avatar from '../Avatar.jsx'
import UserLink from '../UserLink.jsx'

const PAGE_SIZE = 20

// O que dá para dizer da relação com a pessoa, em poucas palavras
function relationNotes(person) {
  const notes = []
  if (person.followStatus === 'Following') notes.push('Você segue')
  if (person.followStatus === 'Requested') notes.push('Pedido enviado')
  if (person.followsMe) notes.push('Segue você')
  return notes
}

// Lista paginada de pessoas da comunidade.
// load({ page, pageSize }) busca uma página; renderActions(person, update, setError) desenha os botões
// da linha, e update(id, changes | null) altera a pessoa na lista (null tira da lista).
export default function PeopleList({ load, renderActions, emptyText, label, onCountChange }) {
  const [state, setState] = useState({ status: 'loading', items: [], page: 1, totalCount: 0, error: '' })
  const [loadingMore, setLoadingMore] = useState(false)
  const [actionError, setActionError] = useState('')

  const fetchFirst = useCallback(() => {
    let active = true
    setState((previous) => ({ ...previous, status: 'loading', error: '' }))
    load({ page: 1, pageSize: PAGE_SIZE })
      .then((data) => {
        if (!active) return
        setState({ status: 'ready', items: data.items, page: 1, totalCount: data.totalCount, error: '' })
        onCountChange?.(data.totalCount)
      })
      .catch((requestError) => {
        if (active) setState({ status: 'error', items: [], page: 1, totalCount: 0, error: requestError.message })
      })
    return () => {
      active = false
    }
  }, [load, onCountChange])

  useEffect(() => fetchFirst(), [fetchFirst])

  async function loadMore() {
    setLoadingMore(true)
    try {
      const data = await load({ page: state.page + 1, pageSize: PAGE_SIZE })
      setState((previous) => {
        const known = new Set(previous.items.map((item) => item.id))
        return {
          ...previous,
          items: [...previous.items, ...data.items.filter((item) => !known.has(item.id))],
          page: data.page,
          totalCount: data.totalCount,
        }
      })
    } catch (requestError) {
      setActionError(requestError.message)
    } finally {
      setLoadingMore(false)
    }
  }

  function update(id, changes) {
    setState((previous) => {
      const items =
        changes === null
          ? previous.items.filter((item) => item.id !== id)
          : previous.items.map((item) => (item.id === id ? { ...item, ...changes } : item))
      const totalCount = previous.totalCount - (previous.items.length - items.length)
      onCountChange?.(totalCount)
      return { ...previous, items, totalCount }
    })
  }

  if (state.status === 'loading') {
    return (
      <p className="field-hint" role="status">
        Carregando...
      </p>
    )
  }

  if (state.status === 'error') {
    return (
      <div className="results-state">
        <div className="alert alert-error" role="alert">
          {state.error}
        </div>
        <button type="button" className="btn-secondary" onClick={fetchFirst}>
          Tentar novamente
        </button>
      </div>
    )
  }

  if (state.items.length === 0) return <p className="people-empty">{emptyText}</p>

  return (
    <>
      {actionError && (
        <div className="alert alert-error" role="alert">
          {actionError}
        </div>
      )}
      <ul className="people-list" aria-label={label}>
        {state.items.map((person) => {
          const notes = relationNotes(person)
          return (
            <li key={person.id} className="person">
              <Avatar name={person.displayName || person.name} photoUrl={person.photoUrl} fallbackColor={person.avatarBackgroundColor} size={40} />
              <span className="person-info">
                <UserLink userId={person.id} name={person.displayName || person.name} className="person-name" />
                {person.displayName && <small>@{person.name}</small>}
                <span className="person-notes">
                  {person.isPrivate && <span className="badge badge-private">Perfil privado</span>}
                  {notes.map((note) => (
                    <span key={note}>{note}</span>
                  ))}
                </span>
              </span>
              <span className="person-actions">{renderActions(person, update, setActionError)}</span>
            </li>
          )
        })}
      </ul>
      {state.items.length < state.totalCount && (
        <button type="button" className="btn-secondary people-more" onClick={loadMore} disabled={loadingMore}>
          {loadingMore ? 'Carregando...' : 'Carregar mais'}
        </button>
      )}
    </>
  )
}
