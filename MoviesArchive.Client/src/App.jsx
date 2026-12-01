import { useEffect, useState } from 'react'
import LandingPage from './pages/LandingPage.jsx'
import HomePage from './pages/HomePage.jsx'
import ProfileWorkspace from './pages/ProfileWorkspace.jsx'
import { DEFAULT_PREFERENCES } from './pages/profileOptions.js'
import LoginPage from './pages/LoginPage.jsx'
import SignUpPage from './pages/SignUpPage.jsx'
import ForgotPasswordPage from './pages/ForgotPasswordPage.jsx'
import SupportPage from './pages/SupportPage.jsx'
import ResetPasswordPage from './pages/ResetPasswordPage.jsx'
import ListsPage from './pages/ListsPage.jsx'
import MoviePage from './pages/MoviePage.jsx'
import PlayerPage from './pages/PlayerPage.jsx'
import HistoryPage from './pages/HistoryPage.jsx'
import PlansPage from './pages/PlansPage.jsx'
import SubscriptionPage from './pages/SubscriptionPage.jsx'
import AdminPage from './pages/AdminPage.jsx'
import CommunityPage from './pages/CommunityPage.jsx'
import { OpenUserContext } from './components/userLinkContext.js'
import Avatar from './components/Avatar.jsx'
import Dialog from './components/Dialog.jsx'
import NotificationBell from './components/NotificationBell.jsx'
import { isFollowNotification, isPlanNotification } from './services/notifications.js'
import { clearToken, getUserFromToken, isTokenExpiring, loadToken, saveToken } from './services/token.js'
import { getMyPreferences, getMyProfile, logout, onSessionChange, refreshSession } from './services/api.js'
import './App.css'

// Mesma rota usada pelo back-end ao montar o link do e-mail (PasswordResetService)
const RESET_PATH = '/redefinir-senha'

// Lê a URL uma vez: se veio do link do e-mail, abre direto a tela de nova senha
function getInitialRoute() {
  const resetToken = new URLSearchParams(window.location.search).get('token')
  if (window.location.pathname === RESET_PATH) return { view: 'reset', resetToken }
  return { view: 'landing', resetToken: null }
}

const initialRoute = getInitialRoute()

const DIALOG_TITLES = { login: 'Entrar', signup: 'Criar nova conta' }

// Texto do "Voltar" da ficha, conforme a tela de onde o filme foi aberto
const MOVIE_BACK_LABELS = { lists: 'Voltar às listas', history: 'Voltar ao histórico', community: 'Voltar à comunidade', user: 'Voltar ao perfil', profile: 'Voltar ao meu perfil' }

// Texto do "Voltar" do perfil de outra pessoa, conforme a tela de onde ele foi aberto
const USER_BACK_LABELS = {
  home: 'Voltar ao início',
  movie: 'Voltar à ficha',
  community: 'Voltar à comunidade',
  profile: 'Voltar ao meu perfil',
  user: 'Voltar ao perfil anterior',
}

// Texto do "Voltar" dos planos, conforme a tela de onde a pessoa veio
const PLANS_BACK_LABELS = { movie: 'Voltar à ficha', subscription: 'Voltar à minha assinatura' }

function App() {
  const [token, setToken] = useState(() => loadToken())
  // Ao abrir o site com o JWT vencido, tenta retomar a sessão pelo refresh token antes de decidir
  const [restoring, setRestoring] = useState(() => {
    const stored = loadToken()
    return Boolean(stored && getUserFromToken(stored, { allowExpired: true }) && isTokenExpiring(stored))
  })
  const [view, setView] = useState(initialRoute.view) // 'landing' | 'forgot' | 'support' | 'reset'
  const [dialog, setDialog] = useState(null) // null | 'login' | 'signup' (só para visitantes)
  const [signUpHint, setSignUpHint] = useState('') // título que o visitante quis abrir
  const [resetToken] = useState(initialRoute.resetToken)
  const [notice, setNotice] = useState('')
  const [landingNotice, setLandingNotice] = useState('') // aviso na vitrine, ex.: conta excluída
  const [profile, setProfile] = useState(null)
  const [preferences, setPreferences] = useState(DEFAULT_PREFERENCES)
  const [profileSection, setProfileSection] = useState('public')
  const [profileVisit, setProfileVisit] = useState(0)
  const [authenticatedView, setAuthenticatedView] = useState('home')
  const [selectedMovieId, setSelectedMovieId] = useState(null)
  const [movieOrigin, setMovieOrigin] = useState('home') // tela para onde o "Voltar" da ficha leva
  // Avaliação/resposta a destacar ao abrir a ficha por uma notificação ({ reviewId, replyId, nonce })
  const [movieFocus, setMovieFocus] = useState(null)
  const [movieReturn, setMovieReturn] = useState(null)
  const [playingMovie, setPlayingMovie] = useState(null) // filme aberto no player
  const [homeVisit, setHomeVisit] = useState(0) // muda a cada volta ao início, para zerar a busca
  const [plansNotice, setPlansNotice] = useState('') // aviso no topo dos planos, ex.: vindo do play
  const [plansReturn, setPlansReturn] = useState('home') // para onde o "Voltar" dos planos leva
  const [selectedListId, setSelectedListId] = useState(null) // lista aberta em "Minhas listas", para voltar a ela
  const [selectedUserId, setSelectedUserId] = useState(null) // perfil aberto (de outra pessoa ou o próprio)
  // Telas por onde se chegou ao perfil aberto: o "Voltar" desfaz um passo de cada vez
  const [userTrail, setUserTrail] = useState([])
  const [communityTab, setCommunityTab] = useState('reviews')

  // O JWT vencido não encerra a sessão: o authFetch o renova. Quem encerra é o refresh token recusado.
  const user = restoring ? null : getUserFromToken(token, { allowExpired: true })
  const activeUser = { ...user, ...profile }

  // Remove do storage um token que nem dá para ler
  useEffect(() => {
    if (!restoring && token && !user) clearToken()
  }, [restoring, token, user])

  // Foto, nome atualizado e se é administrador: o botão do perfil no topo e o menu dependem disso
  const userId = user?.id
  useEffect(() => {
    if (!userId) return
    let active = true
    getMyProfile()
      .then((data) => {
        if (active) setProfile(data)
      })
      .catch(() => {
        // Sem o perfil, o topo mostra a inicial do nome do token; a tela de perfil tenta de novo
      })
    return () => {
      active = false
    }
    // Só ao entrar (ou trocar de conta): o token renovado a cada 15 minutos não muda o perfil
  }, [userId])

  useEffect(() => {
    if (!userId) return
    let active = true
    getMyPreferences().then((data) => {
      if (active) setPreferences({ ...DEFAULT_PREFERENCES, ...data })
    }).catch(() => {
      if (active) setPreferences(DEFAULT_PREFERENCES)
    })
    return () => { active = false }
  }, [userId])

  useEffect(() => {
    document.documentElement.dataset.theme = preferences.themeKey || 'classic'
    document.documentElement.dataset.fontScale = preferences.fontScale || 'normal'
  }, [preferences.themeKey, preferences.fontScale])

  useEffect(() => {
    if (!restoring) return
    refreshSession()
      .then((newToken) => setToken(newToken))
      .catch(() => {
        clearToken()
        setToken(null)
      })
      .finally(() => setRestoring(false))
  }, [restoring])

  // JWT renovado no meio do uso, ou sessão encerrada (refresh token vencido ou revogado)
  useEffect(
    () =>
      onSessionChange((event, newToken) => {
        if (event === 'refreshed') {
          setToken(newToken)
          return
        }
        setToken(null)
        setProfile(null)
        setPreferences(DEFAULT_PREFERENCES)
        setAuthenticatedView('home')
        setView('landing')
        setLandingNotice('Sua sessão expirou. Entre de novo para continuar.')
      }),
    [],
  )

  // Tira o token da barra de endereço ao sair da tela de nova senha
  function leaveResetRoute() {
    if (window.location.pathname === RESET_PATH) window.history.replaceState(null, '', '/')
  }

  function openLogin(message = '') {
    setNotice(message)
    setLandingNotice('')
    setDialog('login')
  }

  function openSignUp(hint = '') {
    setSignUpHint(hint)
    setLandingNotice('')
    setDialog('signup')
  }

  function closeDialog() {
    setDialog(null)
  }

  function openForgotPassword() {
    leaveResetRoute()
    setDialog(null)
    setView('forgot')
  }

  function openSupport() {
    setDialog(null)
    setView('support')
    window.scrollTo(0, 0)
  }

  function backToLanding() {
    leaveResetRoute()
    setView('landing')
  }

  function handleLoggedIn(newToken) {
    saveToken(newToken)
    setToken(newToken)
    setProfile(null)
    setPreferences(DEFAULT_PREFERENCES)
    setSelectedListId(null)
    setAuthenticatedView('home')
    setNotice('')
    setDialog(null)
  }

  function handleLogout() {
    logout()
    clearToken()
    setToken(null)
    setProfile(null)
    setPreferences(DEFAULT_PREFERENCES)
    setAuthenticatedView('home')
    setDialog(null)
    setView('landing')
  }

  function handleAccountDeleted() {
    handleLogout()
    setLandingNotice('Sua conta foi excluída.')
  }

  function goHome() {
    setUserTrail([])
    setAuthenticatedView('home')
    setHomeVisit((count) => count + 1)
  }

  function openMovie(movieId, origin = 'home', focus = null) {
    setMovieReturn({ userId: selectedUserId, userTrail })
    setSelectedMovieId(movieId)
    setMovieOrigin(origin)
    setMovieFocus(focus)
    setAuthenticatedView('movie')
    window.scrollTo(0, 0)
  }

  function leaveMovie() {
    if (movieOrigin === 'lists') setAuthenticatedView('lists')
    else if (movieOrigin === 'history') setAuthenticatedView('history')
    else if (movieOrigin === 'community') setAuthenticatedView('community')
    else if (movieOrigin === 'user' && (movieReturn?.userId || selectedUserId)) {
      if (movieReturn) {
        setSelectedUserId(movieReturn.userId)
        setUserTrail(movieReturn.userTrail)
      }
      setAuthenticatedView('user')
    }
    else if (movieOrigin === 'profile') setAuthenticatedView('profile')
    else goHome()
  }

  // Perfil de alguém: guarda a tela atual (e o perfil aberto, se for o caso) para o "Voltar"
  function openUser(userId) {
    if (authenticatedView === 'user' && userId === selectedUserId) return
    setUserTrail((trail) => [...trail, { view: authenticatedView, userId: selectedUserId, movieId: selectedMovieId, movieOrigin, movieFocus, movieReturn }])
    setSelectedUserId(userId)
    setAuthenticatedView('user')
    window.scrollTo(0, 0)
  }

  function leaveUser() {
    const previous = userTrail[userTrail.length - 1]
    setUserTrail((trail) => trail.slice(0, -1))
    if (!previous || previous.view === 'home') {
      goHome()
      return
    }
    setSelectedUserId(previous.userId)
    if (previous.view === 'movie') {
      setSelectedMovieId(previous.movieId)
      setMovieOrigin(previous.movieOrigin)
      setMovieFocus(previous.movieFocus)
      setMovieReturn(previous.movieReturn)
    }
    setAuthenticatedView(previous.view)
    window.scrollTo(0, 0)
  }

  function openCommunity(tab = 'reviews') {
    setCommunityTab(tab)
    setAuthenticatedView('community')
    window.scrollTo(0, 0)
  }

  // Minhas listas, histórico, assinatura, administração e sair ficam dentro do perfil
  function openProfile(section = 'public') {
    if (typeof section !== 'string') section = 'public'
    setProfileSection(section)
    setProfileVisit((value) => value + 1)
    setAuthenticatedView('profile')
    window.scrollTo(0, 0)
  }

  function openFromProfile(view) {
    setAuthenticatedView(view)
    window.scrollTo(0, 0)
  }

  // Chamado pela ficha depois de registrar a visualização no histórico
  function openPlayer(movie) {
    setPlayingMovie(movie)
    setAuthenticatedView('player')
    window.scrollTo(0, 0)
  }

  // Planos: o "Voltar" retorna para a tela de onde a pessoa veio
  function openPlans(from = 'home', message = '') {
    setPlansReturn(from)
    setPlansNotice(message)
    setAuthenticatedView('plans')
    window.scrollTo(0, 0)
  }

  function leavePlans() {
    if (plansReturn === 'movie') setAuthenticatedView('movie')
    else if (plansReturn === 'subscription') setAuthenticatedView('subscription')
    else goHome()
  }

  // Muda quando um convite é respondido pelo sino: recarrega "Minha assinatura" se estiver aberta
  const [subscriptionVersion, setSubscriptionVersion] = useState(0)

  function openSubscription() {
    setAuthenticatedView('subscription')
    window.scrollTo(0, 0)
  }

  const userBackLabel = USER_BACK_LABELS[userTrail[userTrail.length - 1]?.view] ?? 'Voltar ao início'

  return (
    <OpenUserContext.Provider value={user ? openUser : null}>
      <main className="app">
        <header className="app-header">
          {user ? (
              <button type="button" className="brand brand-button" onClick={goHome}>
                Movies Archive
              </button>
          ) : (
              <div className="brand">Movies Archive</div>
          )}

          {!user && !restoring && view === 'landing' && (
              <nav className="visitor-nav" aria-label="Acesso à conta">
                <button type="button" className="btn-secondary" onClick={() => openLogin()}>
                  Entrar
                </button>
                <button type="button" className="btn-primary" onClick={() => openSignUp()}>
                  Criar conta
                </button>
              </nav>
          )}

          {user && view !== 'reset' && (
              <div className="header-actions">
              <NotificationBell
                  token={token}
                  onOpen={(notification) =>
                      isFollowNotification(notification)
                        ? openUser(notification.actorId)
                        : isPlanNotification(notification)
                        ? openSubscription()
                        : openMovie(notification.movieId, 'home', {
                            reviewId: notification.reviewId,
                            replyId: notification.replyId,
                            nonce: notification.id,
                          })
                  }
                  onInviteAnswered={() => setSubscriptionVersion((version) => version + 1)}
              />
              {/* Única entrada para o perfil, onde ficam listas, histórico, assinatura e sair */}
              <button
                  type="button"
                  className={authenticatedView === 'profile' ? 'profile-menu-button is-current' : 'profile-menu-button'}
                  onClick={openProfile}
                  aria-label="Meu perfil"
                  aria-current={authenticatedView === 'profile' ? 'page' : undefined}
                  title="Abrir meu perfil"
                  disabled={restoring}
              >
                <span className="profile-menu-photo">
                  <Avatar name={activeUser.displayName || activeUser.name || ''} photoUrl={activeUser.photoUrl} fallbackColor={activeUser.avatarBackgroundColor} size={48} />
                </span>
                <span className="profile-menu-text">
                  <span className="profile-menu-name">{activeUser.displayName || activeUser.name}</span>
                  <span className="profile-menu-hint">
                    {activeUser.isAdmin ? 'Meu perfil · Admin' : 'Meu perfil'} <span aria-hidden="true">▸</span>
                  </span>
                </span>
              </button>
              </div>
          )}
        </header>

        {view === 'reset' ? (
            // O link do e-mail tem prioridade, mesmo com alguém logado no navegador
            <ResetPasswordPage
                resetToken={resetToken}
                onPasswordReset={(msg) => {
                  leaveResetRoute()
                  handleLogout()
                  openLogin(msg)
                }}
                onGoToForgotPassword={openForgotPassword}
            />
        ) : restoring ? (
            <section className="window home-window" aria-labelledby="sessao-titulo">
              <div className="window-title">
                <h1 id="sessao-titulo">Movies Archive</h1>
              </div>
              <div className="window-body">
                <div className="progress" role="status">
                  <div className="progress-track" aria-hidden="true">
                    <span className="progress-bar" />
                  </div>
                  <span>Retomando sua sessão...</span>
                </div>
              </div>
            </section>
        ) : user ? (
            authenticatedView === 'profile' ? (
                <ProfileWorkspace
                    key={`own-${profileVisit}`}
                    token={token}
                    user={activeUser}
                    targetUserId={user.id}
                    initialSection={profileSection}
                    viewerPreferences={preferences}
                    onPreferencesChanged={setPreferences}
                    onProfileUpdated={setProfile}
                    onBack={goHome}
                    onAccountDeleted={handleAccountDeleted}
                    onOpenLists={() => openFromProfile('lists')}
                    onOpenCommunity={() => openCommunity()}
                    onOpenHistory={() => openFromProfile('history')}
                    onOpenSubscription={() => openFromProfile('subscription')}
                    onOpenAdmin={() => openFromProfile('admin')}
                    onLogout={handleLogout}
                    onOpenMovie={(id) => openMovie(id, 'profile')}
                />
            ) : authenticatedView === 'movie' ? (
                <MoviePage
                    key={`${selectedMovieId}-${movieFocus?.nonce ?? ''}`}
                    movieId={selectedMovieId}
                    focus={movieFocus}
                    token={token}
                    user={activeUser}
                    backLabel={MOVIE_BACK_LABELS[movieOrigin] ?? 'Voltar ao início'}
                    onBack={leaveMovie}
                    onPlay={openPlayer}
                    onRequirePlan={(movie) => openPlans('movie', `Assine um plano para assistir a ${movie.title}.`)}
                />
            ) : authenticatedView === 'plans' ? (
                <PlansPage
                    token={token}
                    notice={plansNotice}
                    backLabel={PLANS_BACK_LABELS[plansReturn] ?? 'Voltar ao início'}
                    onBack={leavePlans}
                    onOpenSubscription={openSubscription}
                    onOpenProfile={openProfile}
                />
            ) : authenticatedView === 'subscription' ? (
                <SubscriptionPage
                    key={subscriptionVersion}
                    token={token}
                    user={activeUser}
                    onBack={openProfile}
                    onOpenPlans={() => openPlans('subscription')}
                    onOpenProfile={openProfile}
                />
            ) : authenticatedView === 'player' && playingMovie ? (
                <PlayerPage
                    movie={playingMovie}
                    onBack={() => setAuthenticatedView('movie')}
                />
            ) : authenticatedView === 'history' ? (
                <HistoryPage
                    token={token}
                    onBack={openProfile}
                    onExplore={goHome}
                    onOpenMovie={(movieId) => openMovie(movieId, 'history')}
                />
            ) : authenticatedView === 'lists' ? (
                <ListsPage
                    token={token}
                    initialListId={selectedListId}
                    onSelectList={setSelectedListId}
                    onBack={openProfile}
                    onOpenMovie={(movieId) => openMovie(movieId, 'lists')}
                />
            ) : authenticatedView === 'community' ? (
                <CommunityPage
                    key={communityTab}
                    token={token}
                    user={activeUser}
                    initialTab={communityTab}
                    onBack={openProfile}
                    onOpenMovie={(movieId) => openMovie(movieId, 'community')}
                />
            ) : authenticatedView === 'user' && selectedUserId ? (
                <ProfileWorkspace
                    key={selectedUserId}
                    targetUserId={selectedUserId}
                    token={token}
                    user={activeUser}
                    backLabel={userBackLabel}
                    viewerPreferences={preferences}
                    onPreferencesChanged={setPreferences}
                    onProfileUpdated={setProfile}
                    onOpenMySection={openProfile}
                    onBack={leaveUser}
                    onOpenLists={() => openFromProfile('lists')}
                    onOpenCommunity={() => openCommunity()}
                    onOpenHistory={() => openFromProfile('history')}
                    onOpenSubscription={() => openFromProfile('subscription')}
                    onOpenAdmin={() => openFromProfile('admin')}
                    onLogout={handleLogout}
                    onAccountDeleted={handleAccountDeleted}
                    onOpenMovie={(movieId) => openMovie(movieId, 'user')}
                />
            ) : authenticatedView === 'admin' && activeUser.isAdmin ? (
                <AdminPage
                    token={token}
                    user={activeUser}
                    onBack={openProfile}
                />
            ) : (
                <HomePage
                    key={homeVisit}
                    token={token}
                    user={activeUser}
                    onOpenMovie={openMovie}
                />
            )
        ) : view === 'forgot' ? (
            <ForgotPasswordPage
                onGoToLogin={() => {
                  backToLanding()
                  openLogin()
                }}
              onGoToSignUp={() => { backToLanding(); openSignUp() }}
              onGoToSupport={openSupport}
            />
        ) : view === 'support' ? (
            <SupportPage onGoToLogin={() => { backToLanding(); openLogin() }} />
        ) : (
            <LandingPage notice={landingNotice} onSignUp={openSignUp} onLogin={() => openLogin()} />
        )}

        {!user && dialog && (
            <Dialog title={DIALOG_TITLES[dialog]} onClose={closeDialog}>
              {dialog === 'login' ? (
                  <LoginPage
                      notice={notice}
                      onLoggedIn={handleLoggedIn}
                      onGoToSignUp={() => openSignUp()}
                      onGoToForgotPassword={openForgotPassword}
                      onGoToSupport={openSupport}
                  />
              ) : (
                  <SignUpPage
                      hint={signUpHint}
                      onLoggedIn={handleLoggedIn}
                      onSignedUp={(msg) => openLogin(msg)}
                      onGoToLogin={() => openLogin()}
                  />
              )}
            </Dialog>
        )}
      </main>
    </OpenUserContext.Provider>
  )
}

export default App
