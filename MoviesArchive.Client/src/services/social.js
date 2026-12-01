import { authFetch } from './api.js'

// Comunidade: busca de pessoas, perfis, seguir, pedidos, bloqueio e privacidade.
// Listas paginadas: { items, page, pageSize, totalCount, totalPages }.
// Pessoa (UserSummaryDto): { id, name, photoUrl, isPrivate, followStatus, followsMe }
// followStatus: 'None' | 'Requested' (pedido esperando resposta) | 'Following'
// Respostas de seguir/bloquear (FollowStateDto): { followStatus, followsMe, blockedByMe, followersCount }

// Nome das contas anonimizadas: não têm perfil para abrir
export const REMOVED_USER_NAME = 'Usuário removido'

function paged(path, { page = 1, pageSize = 20, ...rest } = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) })
  for (const [key, value] of Object.entries(rest)) if (value != null) params.set(key, String(value))
  return `${path}?${params}`
}

/** GET /api/users/search?q= */
export function searchUsers(query, { page, pageSize } = {}, token) {
  return authFetch(paged('/api/users/search', { page, pageSize, q: query }), token)
}

/** GET /api/community/reviews — feed de avaliações recentes com quem você segue no início. */
export function getCommunityReviews({ page = 1, pageSize = 20 } = {}, token) {
  return authFetch(paged('/api/community/reviews', { page, pageSize }), token)
}

/** GET /api/community/lists — listas públicas recentes com quem você segue no início. */
export function getCommunityLists({ page = 1, pageSize = 20 } = {}, token) {
  return authFetch(paged('/api/community/lists', { page, pageSize }), token)
}

/** GET /api/users/{id}/profile — nome, foto, contadores e a relação com quem vê */
export function getUserProfile(userId, token) {
  return authFetch(`/api/users/${userId}/profile`, token)
}

/** GET /api/users/{id}/reviews — avaliações com o filme (403 em perfil privado) */
export function getUserReviews(userId, { page, pageSize = 10 } = {}, token) {
  return authFetch(paged(`/api/users/${userId}/reviews`, { page, pageSize }), token)
}

/** GET /api/users/{id}/activity — eventos de avaliações e listas que o visitante pode ver. */
export function getUserActivity(userId, { page, pageSize = 10 } = {}, token) {
  return authFetch(paged(`/api/users/${userId}/activity`, { page, pageSize }), token)
}

/** GET /api/users/{id}/lists — listas públicas (vazio em perfil privado) */
export function getUserLists(userId, token) {
  return authFetch(`/api/users/${userId}/lists`, token)
}

/** GET /api/users/{id}/followers */
export function getFollowers(userId, { page, pageSize } = {}, token) {
  return authFetch(paged(`/api/users/${userId}/followers`, { page, pageSize }), token)
}

/** GET /api/users/{id}/following */
export function getFollowing(userId, { page, pageSize } = {}, token) {
  return authFetch(paged(`/api/users/${userId}/following`, { page, pageSize }), token)
}

/** PUT /api/users/{id}/follow — segue (perfil público) ou pede para seguir (privado) */
export function followUser(userId, token) {
  return authFetch(`/api/users/${userId}/follow`, token, { method: 'PUT' })
}

/** DELETE /api/users/{id}/follow — deixa de seguir ou cancela o pedido */
export function unfollowUser(userId, token) {
  return authFetch(`/api/users/${userId}/follow`, token, { method: 'DELETE' })
}

/** DELETE /api/users/me/followers/{id} — tira a pessoa dos seus seguidores */
export function removeFollower(userId, token) {
  return authFetch(`/api/users/me/followers/${userId}`, token, { method: 'DELETE' })
}

/** GET /api/users/me/follow-requests */
export function getFollowRequests({ page, pageSize } = {}, token) {
  return authFetch(paged('/api/users/me/follow-requests', { page, pageSize }), token)
}

/** POST /api/users/me/follow-requests/{id}/accept */
export function acceptFollowRequest(userId, token) {
  return authFetch(`/api/users/me/follow-requests/${userId}/accept`, token, { method: 'POST' })
}

/** POST /api/users/me/follow-requests/{id}/decline */
export function declineFollowRequest(userId, token) {
  return authFetch(`/api/users/me/follow-requests/${userId}/decline`, token, { method: 'POST' })
}

/** PUT /api/users/{id}/block */
export function blockUser(userId, token) {
  return authFetch(`/api/users/${userId}/block`, token, { method: 'PUT' })
}

/** DELETE /api/users/{id}/block */
export function unblockUser(userId, token) {
  return authFetch(`/api/users/${userId}/block`, token, { method: 'DELETE' })
}

/** GET /api/users/me/blocked */
export function getBlockedUsers({ page, pageSize } = {}, token) {
  return authFetch(paged('/api/users/me/blocked', { page, pageSize }), token)
}

/** PUT /api/users/me/privacy — { isPrivate } */
export function setProfilePrivacy(isPrivate, token) {
  return authFetch('/api/users/me/privacy', token, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ isPrivate }),
  })
}
