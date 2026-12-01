import { useEffect, useState } from 'react'
import Avatar from '../Avatar.jsx'
import UserLink from '../UserLink.jsx'
import { formatDateTime } from '../../utils/dates.js'
import './CommunityFeed.css'

const PAGE_SIZE = 20

function FeedAuthor({ author, date, followed, dateLabel }) {
  return (
    <div className="community-feed-author">
      <Avatar name={author.displayName || author.name} photoUrl={author.photoUrl} fallbackColor={author.avatarBackgroundColor} size={44} />
      <div>
        <UserLink userId={author.id} name={author.displayName || author.name} className="community-feed-author-link" />
        {author.displayName && <small>@{author.name}</small>}
      </div>
      {followed && <span className="community-feed-following">Você segue</span>}
      <time dateTime={date}>{dateLabel ? `${dateLabel} ${formatDateTime(date)}` : formatDateTime(date)}</time>
    </div>
  )
}

function ReviewCard({ item, onOpenMovie }) {
  const review = item.review
  return (
    <article className="community-feed-card community-review-card">
      <FeedAuthor author={item.author} date={review.createdAt} dateLabel="Avaliou em" followed={item.author.followStatus === 'Following'} />
      <div className="community-review-content">
        {review.posterUrl && <img src={review.posterUrl} alt={`Pôster de ${review.movieTitle}`} loading="lazy" />}
        <div>
          <h2><button type="button" className="community-feed-movie-link" onClick={() => onOpenMovie?.(review.movieId)}>{review.movieTitle}</button></h2>
          <strong className="community-review-rating" aria-label={`Nota ${review.rating} de 5`}>★ {review.rating} / 5</strong>
          {review.comment && <p>{review.comment}</p>}
          <small>{review.likeCount} curtidas · {review.replyCount} respostas</small>
        </div>
      </div>
    </article>
  )
}

function ListCard({ item, onOpenMovie }) {
  return (
    <article className="community-feed-card community-list-card">
      <FeedAuthor author={item.author} date={item.updatedAt} dateLabel="Alterada em" followed={item.author.followStatus === 'Following'} />
      <h2>{item.title}</h2>
      {item.description && <p className="community-list-description">{item.description}</p>}
      <p className="community-list-count">{item.itemCount} {item.itemCount === 1 ? 'filme' : 'filmes'}</p>
      {item.previewItems?.length > 0 && (
        <ul className="community-list-preview" aria-label={`Filmes da lista ${item.title}`}>
          {item.previewItems.map((movie) => (
            <li key={movie.movieId}>
              <button type="button" onClick={() => onOpenMovie?.(movie.movieId)} title={`Abrir ${movie.movieTitle}`}>
                {movie.posterUrl ? <img src={movie.posterUrl} alt="" loading="lazy" /> : <span aria-hidden="true">▧</span>}
                <span>{movie.movieTitle}</span>
              </button>
            </li>
          ))}
        </ul>
      )}
    </article>
  )
}

export default function CommunityFeed({ kind, load, onOpenMovie }) {
  const [page, setPage] = useState(1)
  const [reload, setReload] = useState(0)
  const [state, setState] = useState({ status: 'loading', data: null, error: '' })

  useEffect(() => {
    let active = true
    setState({ status: 'loading', data: null, error: '' })
    load({ page, pageSize: PAGE_SIZE })
      .then((data) => { if (active) setState({ status: 'ready', data, error: '' }) })
      .catch((error) => { if (active) setState({ status: 'error', data: null, error: error.message }) })
    return () => { active = false }
  }, [load, page, reload])

  if (state.status === 'loading') return <p className="field-hint" role="status">Carregando publicações…</p>
  if (state.status === 'error') return <div className="results-state"><div className="alert alert-error" role="alert">{state.error}</div><button type="button" className="btn-secondary" onClick={() => setReload((value) => value + 1)}>Tentar novamente</button></div>

  const items = state.data.items || []
  if (!items.length) return <p className="people-empty">{kind === 'reviews' ? 'Ainda não há avaliações públicas para mostrar.' : 'Ainda não há listas públicas para mostrar.'}</p>

  return (
    <div className="community-feed">
      <div className="community-feed-items">
        {items.map((item) => kind === 'reviews'
          ? <ReviewCard key={item.review.id} item={item} onOpenMovie={onOpenMovie} />
          : <ListCard key={item.id} item={item} onOpenMovie={onOpenMovie} />)}
      </div>
      {state.data.totalPages > 1 && (
        <nav className="community-feed-pagination" aria-label="Paginação do feed">
          <button type="button" className="btn-secondary" disabled={page <= 1} onClick={() => setPage((value) => value - 1)}>Anterior</button>
          <span>Página {page} de {state.data.totalPages}</span>
          <button type="button" className="btn-secondary" disabled={page >= state.data.totalPages} onClick={() => setPage((value) => value + 1)}>Próxima</button>
        </nav>
      )}
    </div>
  )
}
