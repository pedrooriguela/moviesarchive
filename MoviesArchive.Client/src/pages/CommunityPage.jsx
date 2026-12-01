import { useCallback, useEffect, useState } from 'react'
import FollowButton from '../components/social/FollowButton.jsx'
import PeopleList from '../components/social/PeopleList.jsx'
import CommunityFeed from '../components/social/CommunityFeed.jsx'
import {
  acceptFollowRequest,
  declineFollowRequest,
  getBlockedUsers,
  getFollowers,
  getFollowing,
  getFollowRequests,
  removeFollower,
  searchUsers,
  unblockUser,
  getCommunityLists,
  getCommunityReviews,
} from '../services/social.js'

const SEARCH_DELAY_MS = 300

// Botão de seguir dentro de uma linha: atualiza a pessoa na lista com o resultado
function rowFollowButton(person, update, setError, token) {
  return (
    <FollowButton
      person={person}
      token={token}
      small
      onError={setError}
      onChange={(state) => update(person.id, { followStatus: state.followStatus, followsMe: state.followsMe })}
    />
  )
}

// Botão que chama a API e depois altera (ou tira) a pessoa da lista
function ActionButton({ label, busyLabel, className = 'btn-secondary btn-small', action, onDone, setError }) {
  const [busy, setBusy] = useState(false)

  async function handleClick() {
    setBusy(true)
    setError('')
    try {
      onDone(await action())
    } catch (requestError) {
      setError(requestError.message)
      setBusy(false)
    }
  }

  return (
    <button type="button" className={className} onClick={handleClick} disabled={busy}>
      {busy ? busyLabel : label}
    </button>
  )
}

function SearchPanel({ token }) {
  const [query, setQuery] = useState('')
  const [term, setTerm] = useState('')

  // Busca enquanto digita, sem uma requisição por tecla
  useEffect(() => {
    const timer = setTimeout(() => setTerm(query.trim()), SEARCH_DELAY_MS)
    return () => clearTimeout(timer)
  }, [query])

  const load = useCallback((paging) => searchUsers(term, paging, token), [term, token])

  return (
    <>
      <div className="field">
        <label htmlFor="comunidade-busca">Nome de usuário</label>
        <input
          id="comunidade-busca"
          type="search"
          placeholder="Buscar pessoas..."
          autoComplete="off"
          maxLength={50}
          value={query}
          onChange={(event) => setQuery(event.target.value)}
        />
      </div>
      <p className="field-hint">Conheça os perfis cadastrados ou busque por um nome de usuário.</p>
      <PeopleList
        key={term}
        load={load}
        label={term ? 'Resultado da busca' : 'Pessoas para conhecer'}
        emptyText={term ? `Ninguém com "${term}" no nome.` : 'Nenhuma pessoa disponível no momento.'}
        renderActions={(person, update, setError) => rowFollowButton(person, update, setError, token)}
      />
    </>
  )
}

const PROFILE_TABS = [
  { id: 'search', label: 'Encontrar pessoas' },
  { id: 'following', label: 'Seguindo' },
  { id: 'followers', label: 'Seguidores' },
  { id: 'requests', label: 'Pedidos' },
  { id: 'blocked', label: 'Bloqueados' },
]

const COMMUNITY_TABS = [
  { id: 'reviews', label: 'Avaliações' },
  { id: 'lists', label: 'Listas' },
  { id: 'profiles', label: 'Perfis' },
]

// Comunidade: encontrar pessoas e cuidar de quem você segue, de quem segue você,
// dos pedidos para seguir (perfil privado) e de quem você bloqueou
export default function CommunityPage({ token, user, initialTab = 'reviews', onBack, onOpenMovie }) {
  const initialProfileTab = PROFILE_TABS.some((item) => item.id === initialTab) ? initialTab : 'search'
  const initialCommunityTab = COMMUNITY_TABS.some((item) => item.id === initialTab) ? initialTab : 'profiles'
  const [tab, setTab] = useState(initialProfileTab)
  const [communityTab, setCommunityTab] = useState(initialCommunityTab)
  const [requestCount, setRequestCount] = useState(null)

  // Quantidade de pedidos no rótulo da aba, antes mesmo de abri-la
  useEffect(() => {
    let active = true
    getFollowRequests({ page: 1, pageSize: 1 }, token)
      .then((data) => {
        if (active) setRequestCount(data.totalCount)
      })
      .catch(() => {
        // O número é um extra: sem ele, a aba continua funcionando
      })
    return () => {
      active = false
    }
  }, [token])

  const loadFollowing = useCallback((paging) => getFollowing(user.id, paging, token), [user.id, token])
  const loadFollowers = useCallback((paging) => getFollowers(user.id, paging, token), [user.id, token])
  const loadRequests = useCallback((paging) => getFollowRequests(paging, token), [token])
  const loadBlocked = useCallback((paging) => getBlockedUsers(paging, token), [token])
  const loadReviews = useCallback((paging) => getCommunityReviews(paging, token), [token])
  const loadLists = useCallback((paging) => getCommunityLists(paging, token), [token])

  function handleTabKey(event, index, tabs, changeTab) {
    if (event.key !== 'ArrowRight' && event.key !== 'ArrowLeft') return
    event.preventDefault()
    const next = (index + (event.key === 'ArrowRight' ? 1 : tabs.length - 1)) % tabs.length
    changeTab(tabs[next].id)
    document.getElementById(`comunidade-aba-${tabs[next].id}`)?.focus()
  }

  function renderProfilePanel() {
    if (tab === 'search') return <SearchPanel token={token} />

    if (tab === 'following') {
      return (
        <PeopleList
          load={loadFollowing}
          label="Pessoas que você segue"
          emptyText="Você ainda não segue ninguém. Procure pessoas na aba Encontrar pessoas."
          renderActions={(person, update, setError) => rowFollowButton(person, update, setError, token)}
        />
      )
    }

    if (tab === 'followers') {
      return (
        <PeopleList
          load={loadFollowers}
          label="Seus seguidores"
          emptyText="Ninguém segue você ainda."
          renderActions={(person, update, setError) => (
            <>
              {person.followStatus !== 'Following' && rowFollowButton(person, update, setError, token)}
              <ActionButton
                label="Remover"
                busyLabel="Removendo…"
                className="link-button is-danger"
                setError={setError}
                action={() => removeFollower(person.id, token)}
                onDone={() => update(person.id, null)}
              />
            </>
          )}
        />
      )
    }

    if (tab === 'requests') {
      return (
        <PeopleList
          load={loadRequests}
          label="Pedidos para seguir você"
          emptyText="Nenhum pedido esperando resposta. Pedidos só chegam quando o seu perfil é privado."
          onCountChange={setRequestCount}
          renderActions={(person, update, setError) => (
            <>
              <ActionButton
                label="Aceitar"
                busyLabel="Aceitando…"
                className="btn-primary btn-small"
                setError={setError}
                action={() => acceptFollowRequest(person.id, token)}
                onDone={() => update(person.id, null)}
              />
              <ActionButton
                label="Recusar"
                busyLabel="Recusando…"
                setError={setError}
                action={() => declineFollowRequest(person.id, token)}
                onDone={() => update(person.id, null)}
              />
            </>
          )}
        />
      )
    }

    return (
      <PeopleList
        load={loadBlocked}
        label="Pessoas bloqueadas"
        emptyText="Você não bloqueou ninguém. Para bloquear alguém, abra o perfil da pessoa."
        renderActions={(person, update, setError) => (
          <ActionButton
            label="Desbloquear"
            busyLabel="Desbloqueando…"
            setError={setError}
            action={() => unblockUser(person.id, token)}
            onDone={() => update(person.id, null)}
          />
        )}
      />
    )
  }

  return (
    <section className="window home-window community-window" aria-labelledby="comunidade-titulo">
      <div className="window-title">
        <h1 id="comunidade-titulo">Comunidade</h1>
      </div>

      <nav className="menubar" aria-label="Navegação">
        <button type="button" onClick={onBack}>
          ← Voltar ao perfil
        </button>
      </nav>

      <div className="window-body community-body">
        <div className="tabs community-primary-tabs" role="tablist" aria-label="Seções da comunidade">
          {COMMUNITY_TABS.map((item, index) => (
            <button
              key={item.id}
              id={`comunidade-aba-${item.id}`}
              type="button"
              role="tab"
              className={communityTab === item.id ? 'tab is-active' : 'tab'}
              aria-selected={communityTab === item.id}
              aria-controls="comunidade-painel"
              tabIndex={communityTab === item.id ? 0 : -1}
              onClick={() => setCommunityTab(item.id)}
              onKeyDown={(event) => handleTabKey(event, index, COMMUNITY_TABS, setCommunityTab)}
            >
              {item.label}
            </button>
          ))}
        </div>

        <div id="comunidade-painel" className="tab-panel community-main-panel" role="tabpanel" aria-labelledby={`comunidade-aba-${communityTab}`}>
          {communityTab === 'reviews' && <CommunityFeed kind="reviews" load={loadReviews} onOpenMovie={onOpenMovie} />}
          {communityTab === 'lists' && <CommunityFeed kind="lists" load={loadLists} onOpenMovie={onOpenMovie} />}
          {communityTab === 'profiles' && <>
            <div className="tabs community-profile-tabs" role="tablist" aria-label="Perfis e conexões">
              {PROFILE_TABS.map((item, index) => (
                <button
                  key={item.id}
                  id={`comunidade-aba-${item.id}`}
                  type="button"
                  role="tab"
                  className={tab === item.id ? 'tab is-active' : 'tab'}
                  aria-selected={tab === item.id}
                  aria-controls="comunidade-perfis-painel"
                  tabIndex={tab === item.id ? 0 : -1}
                  onClick={() => setTab(item.id)}
                  onKeyDown={(event) => handleTabKey(event, index, PROFILE_TABS, setTab)}
                >
                  {item.label}
                  {item.id === 'requests' && requestCount > 0 && (
                    <span className="tab-count" aria-label={`, ${requestCount} esperando resposta`}>
                      {requestCount}
                    </span>
                  )}
                </button>
              ))}
            </div>
            <div id="comunidade-perfis-painel" className="tab-panel" role="tabpanel" aria-labelledby={`comunidade-aba-${tab}`}>
              {renderProfilePanel()}
            </div>
          </>}
        </div>
      </div>
    </section>
  )
}
