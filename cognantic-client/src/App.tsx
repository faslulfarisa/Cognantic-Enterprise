import React, { useEffect, useState } from 'react'
import Header from './components/Header'
import AuthModal from './components/AuthModal'
import type { AuthCompletion } from './components/AuthModal'
import HomePage from './pages/HomePage'
import PatientPage from './pages/patient/PatientPage'
import AdminPage from './pages/admin/AdminPage'
import { useAuth } from './context/AuthContext'
import type { ViewType, AuthRole } from './types/app'
import type { AuthUser } from './types'
import './styles/global.css'

export type { ViewType, AuthRole }

// Use only the current grants returned by the backend.
function hasAdministrationGrant(user: AuthUser | null): boolean {
  return user?.grants.some(grant =>
    (grant.role === 1 && grant.branchId === null) ||
    (grant.role === 2 && grant.branchId !== null)
  ) ?? false
}

const App: React.FC = () => {
  const {
    user,
    isAuthenticated,
    sessionStatus,
    logout,
    refreshIdentity,
  } = useAuth()

  const [view, setView] = useState<ViewType>('home')
  const [authOpen, setAuthOpen] = useState(false)
  const [authCompletion, setAuthCompletion] = useState<AuthCompletion | null>(null)
  const [authVersion, setAuthVersion] = useState(0)
  const [authLinkError, setAuthLinkError] = useState<string | null>(null)
  const [pendingRole, setPendingRole] =useState<AuthRole>('patient')
  // Receive enrollment and recovery links without exposing
// challenge values as visible form fields.
useEffect(() => {
  const handleAuthLink = () => {
    const fragment = window.location.hash.slice(1)

    if (!fragment) return

    const params = new URLSearchParams(fragment)

    if (
      !params.has('auth') &&
      !params.has('challengeId') &&
      !params.has('token')
    ) {
      return
    }

    // Remove sensitive fragment values from the current URL.
    window.history.replaceState(
      window.history.state,
      '',
      window.location.pathname + window.location.search
    )

    const mode = params.get('auth')
    const challengeId = params.get('challengeId')
    const token = params.get('token')

    const guidPattern =
      /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

    if (
      (mode !== 'enrollment' && mode !== 'reset') ||
      params.getAll('auth').length !== 1 ||
      params.getAll('challengeId').length !== 1 ||
      params.getAll('token').length !== 1 ||
      !challengeId ||
      !guidPattern.test(challengeId) ||
      !token ||
      !token.trim() ||
      token.length > 4096
    ) {
      setAuthCompletion(null)
      setAuthOpen(false)
      setView('home')
      setAuthLinkError(
        'Invalid enrollment or recovery link. Request a new authorized link.'
      )
      return
    }

    setAuthLinkError(null)
    setAuthCompletion({
      mode,
      challengeId,
      token,
    })

    setView('home')
    setPendingRole('patient')
    setAuthVersion(previous => previous + 1)
    setAuthOpen(true)
  }

  handleAuthLink()

  window.addEventListener('hashchange', handleAuthLink)

  return () => {
    window.removeEventListener('hashchange', handleAuthLink)
  }
}, [])

  // Role selection represents navigation intent only.
 const openAuth = (role: AuthRole) => {
  setAuthCompletion(null)
  setAuthLinkError(null)
  setPendingRole(role)
  setAuthOpen(true)
}

const closeAuth = () => {
  setAuthCompletion(null)
  setAuthOpen(false)
}

  // Authentication identity comes from the backend.
  const handleAuthSuccess = (authenticatedUser: AuthUser) => {
    setAuthOpen(false)

    if (view !== 'home') return

    if (hasAdministrationGrant(authenticatedUser)) {
      setView('admin')
    } else if (pendingRole === 'patient') {
      setView('patient')
    }
  }

  const handleLogout = async () => {
    setView('home')
    closeAuth()
    try {
      await logout()
    } catch {
      // AuthContext retains the session failure state.
    }
  }

  const renderNotice = (
    title: string,
    message: string,
    action?: React.ReactNode
  ) => (
    <section
      style={{
        maxWidth: 600,
        margin: '64px auto',
        padding: 24,
        textAlign: 'center',
      }}
    >
      <h2>{title}</h2>

      <p role="status" style={{ margin: '16px 0' }}>
        {message}
      </p>

      {action}

      <button
        className="btn"
        onClick={() => setView('home')}
        style={{ margin: 8 }}
      >
        Back to Home
      </button>
    </section>
  )

  const renderView = () => {
    if (view === 'home') {
      return (
        <HomePage
          openAuth={openAuth}
          setView={setView}
        />
      )
    }

    // Legacy clinician workflows remain disabled in P01.
    if (view === 'therapist') {
      return renderNotice(
        'Workspace unavailable',
        'The legacy clinician workspace is not enabled in P01.'
      )
    }

    // Do not render protected pages before session verification.
    if (sessionStatus === 'checking') {
      return renderNotice(
        'Checking session',
        'Verifying your current authentication session.'
      )
    }

    if (sessionStatus === 'unavailable') {
      return renderNotice(
        'Service unavailable',
        'Your authentication session could not be verified.',
        <button
          className="btn btn-forest"
          onClick={() => void refreshIdentity()}
        >
          Retry
        </button>
      )
    }

    if (!isAuthenticated || !user) {
      return renderNotice(
        'Sign in required',
        'Please sign in to access this workspace.',
        <button
          className="btn btn-forest"
          onClick={() => setAuthOpen(true)}
        >
          Sign In
        </button>
      )
    }

    switch (view) {
      case 'patient':
        // Patient ownership must be verified by the portal API.
        return <PatientPage />

      case 'admin':
        if (!hasAdministrationGrant(user)) {
          return renderNotice(
            'Access denied',
            'You do not have an authorized administration grant.'
          )
        }

        return <AdminPage />

      default:
        return (
          <HomePage
            openAuth={openAuth}
            setView={setView}
          />
        )
    }
  }

  return (
    <div className="app-root">
      <Header
        view={view}
        setView={setView}
        openAuth={openAuth}
        isAuthenticated={isAuthenticated}
        userName={user?.name}
        onLogout={handleLogout}
      />

      {sessionStatus === 'unavailable' && view === 'home' && (
        <div role="alert" style={{ padding: 16, textAlign: 'center' }}>
          Authentication service is unavailable.

          <button
            className="btn"
            onClick={() => void refreshIdentity()}
          >
            Retry
          </button>
        </div>
      )}
      {authLinkError && (
  <div
    role="alert"
    style={{ padding: 16, textAlign: 'center', color: '#dc2626' }}
  >
    {authLinkError}
  </div>
)}
      <main className="content-viewport" key={view}>
        {renderView()}
      </main>

      {authOpen && (
  <AuthModal
    key={authVersion}
    completion={authCompletion}
    onDiscardCompletion={() => setAuthCompletion(null)}
    onClose={closeAuth}
    onSuccess={handleAuthSuccess}
  />
)}
    </div>
  )
}

export default App