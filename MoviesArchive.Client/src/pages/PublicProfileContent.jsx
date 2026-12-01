import { useCallback, useEffect, useState } from 'react'
import FollowButton from '../components/social/FollowButton.jsx'
import PeopleList from '../components/social/PeopleList.jsx'
import { getFollowers, getFollowing, getUserActivity, getUserLists, getUserReviews } from '../services/social.js'
import { formatDate, formatDateTime } from '../utils/dates.js'

const EMPTY_PAGING = { items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 }
function useContentRequest(load, enabled) {
  const [state, setState] = useState({ load: null, status: 'ready', data: null, error: '' })
  useEffect(() => {
    if (!enabled) return undefined
    let active = true
    load().then((data) => { if (active) setState({ load, status: 'ready', data, error: '' }) })
      .catch((error) => { if (active) setState({ load, status: 'error', data: null, error: error.message }) })
    return () => { active = false }
  }, [load, enabled])
  if (!enabled) return { status: 'ready', data: null, error: '' }
  return state.load === load ? state : { status: 'loading', data: null, error: '' }
}
function ContentState({ state, children }) {
  if (state.status === 'loading') return <p role="status">Carregando…</p>
  if (state.status === 'error') return <p className="pw-alert is-error" role="alert">{state.error}</p>
  return children
}
function SectionPanel({ title, access, children, emptyText, action }) {
  return <section className="pw-panel pw-content-section"><div className="pw-section-heading"><h2>{title}</h2>{action}</div>
    {access === 'private' ? <p className="pw-private-message">Conteúdo Privado</p> : access === 'empty' ? <p>{emptyText}</p> : children}
  </section>
}
function Pagination({ paging, onPage }) {
  if (paging.totalPages <= 1) return null
  return <div className="pw-pagination"><button type="button" disabled={paging.page <= 1} onClick={() => onPage(paging.page - 1)}>Anterior</button><span>Página {paging.page} de {paging.totalPages}</span><button type="button" disabled={paging.page >= paging.totalPages} onClick={() => onPage(paging.page + 1)}>Próxima</button></div>
}
function Poster({ src, title, className = '' }) {
  const [failed, setFailed] = useState(false)
  return src && !failed ? <img className={className} src={src} alt={`Pôster de ${title}`} loading="lazy" onError={() => setFailed(true)} /> : <div className={`${className} pw-poster-fallback`} aria-label={`Pôster indisponível: ${title}`}><span aria-hidden="true">▧</span>{title}</div>
}
function movieYear(date) { return date ? String(date).slice(0, 4) : 'Ano não informado' }

export default function PublicProfileContent({ profile, token, user, isOwner, onOpenMovie, onOpenList }) {
  const [tab, setTab] = useState('overview')
  const [reviewsPage, setReviewsPage] = useState(1)
  const [listsPage, setListsPage] = useState(1)
  const [activityPage, setActivityPage] = useState(1)
  const access = { reviews: 'empty', lists: 'empty', watchlist: 'empty', activity: 'empty', connections: 'empty', ...profile.sectionAccess }
  const loadLists = useCallback(() => getUserLists(profile.id, token), [profile.id, token])
  const loadReviews = useCallback(() => getUserReviews(profile.id, { page: reviewsPage, pageSize: 10 }, token), [profile.id, token, reviewsPage])
  const loadActivity = useCallback(() => getUserActivity(profile.id, { page: activityPage, pageSize: 10 }, token), [profile.id, token, activityPage])
  const loadFollowers = useCallback((paging) => getFollowers(profile.id, paging, token), [profile.id, token])
  const loadFollowing = useCallback((paging) => getFollowing(profile.id, paging, token), [profile.id, token])
  const lists = useContentRequest(loadLists, (access.lists === 'visible' || access.watchlist === 'visible') && ['overview', 'lists', 'watchlist'].includes(tab))
  const reviews = useContentRequest(loadReviews, access.reviews === 'visible' && ['overview', 'reviews'].includes(tab))
  const activity = useContentRequest(loadActivity, access.activity === 'visible' && tab === 'activity')
  const ordinaryLists = (lists.data || []).filter((list) => !list.isWatchlist)
  const watchlist = (lists.data || []).find((list) => list.isWatchlist)
  const reviewPaging = reviews.data || EMPTY_PAGING
  const activityPaging = activity.data || EMPTY_PAGING

  function changeTab(next) { setTab(next); setReviewsPage(1); setListsPage(1); setActivityPage(1) }
  function peopleActions(person, update, setError) {
    if (person.id === user?.id) return <span className="badge">Você</span>
    return <FollowButton person={person} token={token} small onError={setError} onChange={(result) => update(person.id, result)} />
  }
  function showLists(preview = false) {
    const items = preview ? ordinaryLists.slice(0, 4) : ordinaryLists.slice((listsPage - 1) * 10, listsPage * 10)
    return <SectionPanel title={isOwner ? 'Minhas listas' : 'Listas públicas'} access={access.lists} emptyText="Nenhuma lista pública disponível." action={preview && access.lists === 'visible' ? <button type="button" className="pw-text-button" onClick={() => changeTab('lists')}>Ver todas →</button> : null}>
      <ContentState state={lists}>{items.length ? <div className="pw-list-grid">{items.map((list) => <button type="button" className="pw-list-card" key={list.id} onClick={() => onOpenList(list.id)}>
        {profile.showListCovers && <Poster src={list.items?.[0]?.posterUrl} title={list.title} className="pw-list-cover" />}
        <span className="pw-list-card-copy"><strong>{list.title}</strong>{list.description && <small>{list.description}</small>}<small>▤ {list.items?.length || 0} filmes{isOwner && !list.isPublic ? ' · Particular' : ''}</small></span>
      </button>)}</div> : <p>{isOwner ? 'Nenhuma lista disponível.' : 'Nenhuma lista pública disponível.'}</p>}
      {!preview && <Pagination paging={{ page: listsPage, totalPages: Math.ceil(ordinaryLists.length / 10) }} onPage={setListsPage} />}</ContentState>
    </SectionPanel>
  }
  function showReviews(preview = false) {
    const items = preview ? reviewPaging.items.slice(0, 4) : reviewPaging.items
    return <SectionPanel title="Avaliações" access={access.reviews} emptyText="Nenhuma avaliação pública disponível." action={preview && access.reviews === 'visible' ? <button type="button" className="pw-text-button" onClick={() => changeTab('reviews')}>Ver todas →</button> : null}>
      <ContentState state={reviews}>{items.length ? <div className="pw-review-list">{items.map((review) => <article key={review.id} className="pw-review-card"><Poster src={review.posterUrl} title={review.movieTitle} className="pw-review-poster" /><div><button type="button" className="pw-review-title" onClick={() => onOpenMovie(review.movieId)}>{review.movieTitle}</button><strong>★ {review.rating} / 5</strong>{review.comment && <p>{review.comment}</p>}<time dateTime={review.createdAt}>{formatDateTime(review.createdAt)}</time><small>{review.likeCount || 0} curtidas · {review.replyCount || 0} respostas</small></div></article>)}</div> : <p>Nenhuma avaliação pública disponível.</p>}
      {!preview && <Pagination paging={reviewPaging} onPage={setReviewsPage} />}</ContentState>
    </SectionPanel>
  }
  function showWatchlist(preview = false) {
    const items = preview ? (watchlist?.items || []).slice(0, 6) : watchlist?.items || []
    return <SectionPanel title="Watchlist" access={access.watchlist} emptyText="Nenhum filme público na watchlist." action={watchlist && access.watchlist === 'visible' ? <button type="button" className="pw-text-button" onClick={() => preview ? changeTab('watchlist') : onOpenList(watchlist.id)}>Ver watchlist completa →</button> : null}>
      <ContentState state={lists}>{preview && !profile.showWatchlistPreview ? <p>A prévia da watchlist está desativada.</p> : items.length ? <div className="pw-poster-grid">{items.map((item) => <button type="button" className="pw-movie-card" key={item.movieId} onClick={() => onOpenMovie(item.movieId)}><Poster src={item.posterUrl} title={item.movieTitle} className="pw-movie-poster" /><strong>{item.movieTitle}</strong><small>{movieYear(item.releaseDate)}</small></button>)}</div> : <p>Nenhum filme público na watchlist.</p>}</ContentState>
    </SectionPanel>
  }
  const tabs = [['overview', 'Visão geral'], ['reviews', 'Avaliações'], ['lists', 'Listas'], ['watchlist', 'Watchlist'], ['activity', 'Atividade'], ['followers', 'Seguidores'], ['following', 'Seguindo']]
  return <>
    <nav className="pw-profile-tabs" aria-label="Conteúdo do perfil">{tabs.map(([key, label]) => <button type="button" key={key} aria-current={tab === key ? 'page' : undefined} className={tab === key ? 'is-current' : ''} onClick={() => changeTab(key)}>{label}</button>)}</nav>
    {tab === 'overview' && <>{showLists(true)}{showWatchlist(true)}{showReviews(true)}</>}
    {tab === 'lists' && showLists()}{tab === 'reviews' && showReviews()}{tab === 'watchlist' && showWatchlist()}
    {tab === 'activity' && <SectionPanel title="Atividade recente" access={access.activity} emptyText="Não há atividade pública recente."><ContentState state={activity}>{activityPaging.items.length ? <ol className="pw-activity">{activityPaging.items.map((item) => <li key={item.id}>
      <button type="button" className="pw-text-button" onClick={() => item.type === 'review' ? onOpenMovie(item.movieId) : onOpenList(item.listId)}>{item.type === 'review' ? `Avaliou ${item.movieTitle}` : `Criou a lista ${item.listTitle}`}</button><strong>{item.type === 'review' ? `${item.rating} / 5` : `${item.movieCount} filmes`}</strong><time dateTime={item.createdAt}>{formatDate(item.createdAt)}</time>
    </li>)}</ol> : <p>Não há atividade pública recente.</p>}<Pagination paging={activityPaging} onPage={setActivityPage} /></ContentState></SectionPanel>}
    {['followers', 'following'].includes(tab) && <SectionPanel title={tab === 'followers' ? 'Seguidores' : 'Seguindo'} access={access.connections} emptyText={tab === 'followers' ? 'Ninguém segue este perfil ainda.' : 'Este perfil ainda não segue ninguém.'}>
      <PeopleList key={tab} load={tab === 'followers' ? loadFollowers : loadFollowing} label={tab === 'followers' ? `Seguidores de ${profile.name}` : `Quem ${profile.name} segue`} emptyText={tab === 'followers' ? 'Ninguém segue este perfil ainda.' : 'Este perfil ainda não segue ninguém.'} renderActions={peopleActions} />
    </SectionPanel>}
  </>
}

export function ListDetail({ details, onClose, onOpenMovie }) {
  return <section className="pw-panel pw-list-details"><div className="pw-section-heading"><div><h2>{details.title}</h2>{details.description && <p>{details.description}</p>}</div><button type="button" className="pw-outline-button" onClick={onClose}>Fechar</button></div>
    {(details.items || []).length ? <div className="pw-poster-grid">{details.items.map((item) => <button type="button" className="pw-movie-card" key={item.movieId} onClick={() => onOpenMovie(item.movieId)}><Poster src={item.posterUrl} title={item.movieTitle} className="pw-movie-poster" /><strong>{item.movieTitle}</strong><small>{movieYear(item.releaseDate)}</small></button>)}</div> : <p>Esta lista está vazia.</p>}
  </section>
}
