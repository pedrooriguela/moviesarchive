import { useCallback, useEffect, useState } from 'react'
import Avatar from '../components/Avatar.jsx'
import MovieArt from '../components/MovieArt.jsx'
import { PixelStarRow } from '../components/PixelStar.jsx'
import FollowButton from '../components/social/FollowButton.jsx'
import PeopleList from '../components/social/PeopleList.jsx'
import { formatRating } from '../services/reviews.js'
import {
  acceptFollowRequest,
  blockUser,
  declineFollowRequest,
  getFollowers,
  getFollowing,
  getUserLists,
  getUserProfile,
  getUserReviews,
  removeFollower,
  unblockUser,
} from '../services/social.js'

const DATE_FORMAT = new Intl.DateTimeFormat('pt-BR', { day: 'numeric', month: 'short', year: 'numeric' })
const REVIEWS_PAGE_SIZE = 10

function plural(count, one, many) {
  return `${count} ${count === 1 ? one : many}`
}

function ProfileReviews({ userId, token, onOpenMovie }) {
  const [state, setState] = useState({ status: 'loading', items: [], page: 1, totalCount: 0, error: '' })
  const [loadingMore, setLoadingMore] = useState(false)

  useEffect(() => {
    let active = true
    getUserReviews(userId, { page: 1, pageSize: REVIEWS_PAGE_SIZE }, token)
      .then((data) => {
        if (active) setState({ status: 'ready', items: data.items, page: 1, totalCount: data.totalCount, error: '' })
      })
      .catch((requestError) => {
        if (active) setState({ status: 'error', items: [], page: 1, totalCount: 0, error: requestError.message })
      })
    return () => {
      active = false
    }
  }, [userId, token])

  async function loadMore() {
    setLoadingMore(true)
    try {
      const data = await getUserReviews(userId, { page: state.page + 1, pageSize: REVIEWS_PAGE_SIZE }, token)
      setState((previous) => ({
        ...previous,
        items: [...previous.items, ...data.items.filter((item) => !previous.items.some((known) => known.id === item.id))],
        page: data.page,
        totalCount: data.totalCount,
      }))
    } catch (requestError) {
      setState((previous) => ({ ...previous, error: requestError.message }))
    } finally {
      setLoadingMore(false)
    }
  }

  if (state.status === 'loading') return <p className="field-hint" role="status">Carregando avaliações...</p>
  if (state.status === 'error') return <div className="alert alert-error" role="alert">{state.error}</div>
  if (state.items.length === 0) return <p className="people-empty">Nenhuma avaliação ainda.</p>

  return (
    <>
      <ul className="profile-reviews">
        {state.items.map((review) => (
          <li key={review.id} className="profile-review">
            <div className="profile-review-thumb">
              <MovieArt movie={{ id: review.movieId, title: review.movieTitle, posterUrl: review.posterUrl }} variant="thumb" />
            </div>
            <div className="profile-review-body">
              <p className="profile-review-meta">
                <button type="button" className="link profile-review-movie" onClick={() => onOpenMovie(review.movieId)}>
                  {review.movieTitle}
                </button>
                <span className="review-stars" role="img" aria-label={`Nota ${formatRating(review.rating)} de 5`}>
                  <PixelStarRow value={review.rating} />
                </span>
                <time className="review-date" dateTime={review.createdAt}>
                  {DATE_FORMAT.format(new Date(review.createdAt))}
                </time>
              </p>
              {review.comment ? (
                <p className="review-comment">{review.comment}</p>
              ) : (
                <p className="review-comment is-empty">Avaliou sem comentar.</p>
              )}
              <p className="profile-review-counts">
                {plural(review.likeCount, 'curtida', 'curtidas')}, {plural(review.replyCount, 'resposta', 'respostas')}
              </p>
            </div>
          </li>
        ))}
      </ul>
      {state.error && <div className="alert alert-error" role="alert">{state.error}</div>}
      {state.items.length < state.totalCount && (
        <button type="button" className="btn-secondary people-more" onClick={loadMore} disabled={loadingMore}>
          {loadingMore ? 'Carregando...' : 'Carregar mais'}
        </button>
      )}
    </>
  )
}

function ProfileLists({ userId, token, onOpenMovie }) {
  const [state, setState] = useState({ status: 'loading', lists: [], error: '' })

  useEffect(() => {
    let active = true
    getUserLists(userId, token)
      .then((lists) => {
        if (active) setState({ status: 'ready', lists: lists.filter((list) => list.isPublic), error: '' })
      })
      .catch((requestError) => {
        if (active) setState({ status: 'error', lists: [], error: requestError.message })
      })
    return () => {
      active = false
    }
  }, [userId, token])

  if (state.status === 'loading') return <p className="field-hint" role="status">Carregando listas...</p>
  if (state.status === 'error') return <div className="alert alert-error" role="alert">{state.error}</div>
  if (state.lists.length === 0) return <p className="people-empty">Nenhuma lista pública.</p>

  return (
    <ul className="profile-lists">
      {state.lists.map((list) => (
        <li key={list.id}>
          <details className="profile-list">
            <summary>
              <span className="profile-list-title">{list.isWatchlist ? 'Watchlist' : list.title}</span>
              <span className="profile-list-count">{plural(list.items.length, 'filme', 'filmes')}</span>
            </summary>
            {list.description && <p className="profile-list-description">{list.description}</p>}
            {list.items.length === 0 ? (
              <p className="people-empty">Lista vazia.</p>
            ) : (
              <ol className="profile-list-movies">
                {list.items.map((item) => (
                  <li key={item.movieId}>
                    <button type="button" className="link" onClick={() => onOpenMovie(item.movieId)}>
                      {item.movieTitle}
                    </button>
                  </li>
                ))}
              </ol>
            )}
          </details>
        </li>
      ))}
    </ul>
  )
}

// Perfil de qualquer pessoa (inclusive o próprio, como os outros veem)
export default function UserProfilePage({ userId, token, me, backLabel, onBack, onOpenMovie, onOpenMyProfile }) {
  const [state, setState] = useState({ status: 'loading', profile: null, error: '' })
  const [tab, setTab] = useState('reviews')
  const [reloadKey, setReloadKey] = useState(0)
  const [busy, setBusy] = useState(false)
  const [actionError, setActionError] = useState('')

  useEffect(() => {
    let active = true
    getUserProfile(userId, token)
      .then((profile) => {
        if (active) setState({ status: 'ready', profile, error: '' })
      })
      .catch((requestError) => {
        if (!active) return
        const message =
          requestError.status === 404
            ? 'Perfil não encontrado. A conta pode ter sido excluída.'
            : requestError.message
        setState({ status: 'error', profile: null, error: message })
      })
    return () => {
      active = false
    }
  }, [userId, token, reloadKey])

  // Seguir, bloquear e aceitar mudam o que dá para ver: o perfil é lido de novo
  const refresh = useCallback(() => setReloadKey((key) => key + 1), [])

  const loadFollowers = useCallback((paging) => getFollowers(userId, paging, token), [userId, token])
  const loadFollowing = useCallback((paging) => getFollowing(userId, paging, token), [userId, token])

  async function run(action, confirmText) {
    if (confirmText && !window.confirm(confirmText)) return
    setBusy(true)
    setActionError('')
    try {
      await action()
      refresh()
    } catch (requestError) {
      setActionError(requestError.message)
    } finally {
      setBusy(false)
    }
  }

  const profile = state.profile

  function renderPeopleActions(person, update, setError) {
    if (person.id === me.id) return <span className="badge">Você</span>
    return (
      <FollowButton
        person={person}
        token={token}
        small
        onError={setError}
        onChange={(result) => update(person.id, { followStatus: result.followStatus, followsMe: result.followsMe })}
      />
    )
  }

  function renderContent() {
    if (profile.blockedByMe) {
      return (
        <div className="profile-locked">
          <p>
            Você bloqueou {profile.name}. Vocês não veem as avaliações e respostas um do outro e não podem se seguir.
          </p>
          <button type="button" className="btn-secondary" disabled={busy} onClick={() => run(() => unblockUser(userId, token))}>
            Desbloquear
          </button>
        </div>
      )
    }

    if (!profile.canViewContent) {
      return (
        <div className="profile-locked">
          <p>
            <strong>Este perfil é privado.</strong>{' '}
            {profile.followStatus === 'Requested'
              ? `Seu pedido para seguir ${profile.name} está esperando resposta.`
              : `Peça para seguir ${profile.name} para ver as avaliações, as listas e quem segue.`}
          </p>
        </div>
      )
    }

    const tabs = [
      { id: 'reviews', label: 'Avaliações', count: profile.reviewCount },
      { id: 'lists', label: 'Listas', count: profile.listCount },
      { id: 'followers', label: 'Seguidores', count: profile.followersCount },
      { id: 'following', label: 'Seguindo', count: profile.followingCount },
    ]

    return (
      <>
        <div className="tabs" role="tablist" aria-label={`Perfil de ${profile.name}`}>
          {tabs.map((item) => (
            <button
              key={item.id}
              id={`perfil-aba-${item.id}`}
              type="button"
              role="tab"
              className={tab === item.id ? 'tab is-active' : 'tab'}
              aria-selected={tab === item.id}
              aria-controls="perfil-painel"
              tabIndex={tab === item.id ? 0 : -1}
              onClick={() => setTab(item.id)}
            >
              {item.label} <span className="tab-count is-neutral">{item.count}</span>
            </button>
          ))}
        </div>
        <div id="perfil-painel" className="tab-panel" role="tabpanel" aria-labelledby={`perfil-aba-${tab}`}>
          {tab === 'reviews' ? (
            <ProfileReviews key={reloadKey} userId={userId} token={token} onOpenMovie={onOpenMovie} />
          ) : tab === 'lists' ? (
            <ProfileLists key={reloadKey} userId={userId} token={token} onOpenMovie={onOpenMovie} />
          ) : (
            <PeopleList
              key={`${tab}-${reloadKey}`}
              load={tab === 'followers' ? loadFollowers : loadFollowing}
              label={tab === 'followers' ? `Seguidores de ${profile.name}` : `Quem ${profile.name} segue`}
              emptyText={tab === 'followers' ? 'Ninguém segue este perfil ainda.' : 'Este perfil ainda não segue ninguém.'}
              renderActions={renderPeopleActions}
            />
          )}
        </div>
      </>
    )
  }

  function renderHeader() {
    return (
      <header className="user-profile-header">
        <Avatar name={profile.name} photoUrl={profile.photoUrl} size={88} />
        <div className="user-profile-identity">
          <h2 className="user-profile-name">{profile.name}</h2>
          <p className="user-profile-badges">
            {profile.isMe && <span className="badge">Você</span>}
            {profile.isPrivate && <span className="badge badge-private">Perfil privado</span>}
            {profile.followsMe && <span className="badge">Segue você</span>}
          </p>
          <p className="user-profile-counts">
            <span>
              <strong>{profile.followersCount}</strong> {profile.followersCount === 1 ? 'seguidor' : 'seguidores'}
            </span>
            <span>
              <strong>{profile.followingCount}</strong> seguindo
            </span>
            <span>
              <strong>{profile.reviewCount}</strong> {profile.reviewCount === 1 ? 'avaliação' : 'avaliações'}
            </span>
          </p>
        </div>

        {profile.isMe ? (
          <div className="user-profile-actions">
            <button type="button" className="btn-secondary" onClick={onOpenMyProfile}>
              Editar meu perfil
            </button>
          </div>
        ) : (
          !profile.blockedByMe && (
            <div className="user-profile-actions">
              <FollowButton person={profile} token={token} onError={setActionError} onChange={refresh} />
              {profile.followsMe && (
                <button
                  type="button"
                  className="link-button"
                  disabled={busy}
                  onClick={() =>
                    run(() => removeFollower(userId, token), `Tirar ${profile.name} dos seus seguidores?`)
                  }
                >
                  Remover dos seguidores
                </button>
              )}
              <button
                type="button"
                className="link-button is-danger"
                disabled={busy}
                onClick={() =>
                  run(
                    () => blockUser(userId, token),
                    `Bloquear ${profile.name}? Vocês deixam de se seguir e de ver as avaliações e respostas um do outro.`,
                  )
                }
              >
                Bloquear
              </button>
            </div>
          )
        )}
      </header>
    )
  }

  function renderBody() {
    if (state.status === 'loading' && !profile) {
      return (
        <div className="progress" role="status">
          <div className="progress-track" aria-hidden="true">
            <span className="progress-bar" />
          </div>
          <span>Carregando perfil...</span>
        </div>
      )
    }

    if (state.status === 'error') {
      return (
        <div className="results-state">
          <div className="alert alert-error" role="alert">
            {state.error}
          </div>
          <button type="button" className="btn-secondary" onClick={onBack}>
            {backLabel}
          </button>
        </div>
      )
    }

    return (
      <>
        {renderHeader()}

        {actionError && (
          <div className="alert alert-error" role="alert">
            {actionError}
          </div>
        )}

        {profile.isMe && (
          <p className="user-profile-note">
            É assim que os outros veem o seu perfil. Ele está {profile.isPrivate ? 'privado' : 'público'}: você muda
            isso em Meu perfil.
          </p>
        )}

        {profile.hasRequestedToFollowMe && (
          <div className="user-profile-request" role="status">
            <p>{profile.name} pediu para seguir você.</p>
            <button
              type="button"
              className="btn-primary btn-small"
              disabled={busy}
              onClick={() => run(() => acceptFollowRequest(userId, token))}
            >
              Aceitar
            </button>
            <button
              type="button"
              className="btn-secondary btn-small"
              disabled={busy}
              onClick={() => run(() => declineFollowRequest(userId, token))}
            >
              Recusar
            </button>
          </div>
        )}

        {renderContent()}
      </>
    )
  }

  return (
    <section className="window home-window user-profile-window" aria-labelledby="perfil-usuario-titulo">
      <div className="window-title">
        <h1 id="perfil-usuario-titulo">{profile ? `Perfil de ${profile.name}` : 'Perfil'}</h1>
      </div>

      <nav className="menubar" aria-label="Navegação">
        <button type="button" onClick={onBack}>
          ← {backLabel}
        </button>
      </nav>

      <div className="window-body user-profile-body">{renderBody()}</div>
    </section>
  )
}
