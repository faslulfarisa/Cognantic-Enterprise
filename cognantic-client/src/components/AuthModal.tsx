import React, { useEffect, useRef, useState } from 'react'
import type { AuthRole } from '../types/app'
import type { AuthUser } from '../types'
import { useAuth } from '../context/AuthContext'

type AuthMode = 'login' | 'forgot' | 'reset' | 'enrollment'

interface Props {
  role?: AuthRole
  onClose: () => void
  onSuccess: (user: AuthUser) => void
}

const LogoMark: React.FC = () => (
  <svg width="26" height="26" viewBox="0 0 28 28" fill="none">
    <circle cx="18" cy="7" r="5" fill="white" />
    <rect x="2" y="12" width="24" height="3.5" rx="1.75" fill="white" />
    <circle cx="12" cy="22" r="6" fill="white" />
  </svg>
)

const AuthModal: React.FC<Props> = ({ onClose, onSuccess }) => {
  const {
    login,
    forgotPassword,
    resetPassword,
    completeEnrollment,
    isLoading,
    error,
    clearError,
  } = useAuth()

  const dialogRef = useRef<HTMLDivElement>(null)

  const [mode, setMode] = useState<AuthMode>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [challengeId, setChallengeId] = useState('')
  const [token, setToken] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmPw, setConfirmPw] = useState('')
  const [successMsg, setSuccessMsg] = useState<string | null>(null)
  const [localError, setLocalError] = useState<string | null>(null)

  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null
    return () => previous?.focus()
  }, [])

  useEffect(() => {
    dialogRef.current?.querySelector('input')?.focus()
  }, [mode])

  const switchMode = (nextMode: AuthMode) => {
    clearError()
    setLocalError(null)
    setSuccessMsg(null)
    setPassword('')
    setChallengeId('')
    setToken('')
    setNewPassword('')
    setConfirmPw('')
    setMode(nextMode)
  }

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault()

    if (isLoading) return

    clearError()
    setLocalError(null)
    setSuccessMsg(null)

    try {
      if (mode === 'login') {
        const user = await login(email.trim(), password)
        setPassword('')
        onSuccess(user)
        return
      }

      if (mode === 'forgot') {
        await forgotPassword(email.trim())

        setSuccessMsg(
          'If the account is eligible, recovery instructions will be sent.'
        )

        return
      }

      if (newPassword !== confirmPw) {
        setLocalError('Passwords do not match.')
        return
      }

      if (mode === 'reset') {
        await resetPassword(
          challengeId.trim(),
          token.trim(),
          newPassword
        )
      } else {
        await completeEnrollment(
          challengeId.trim(),
          token.trim(),
          newPassword
        )
      }

      const message =
        mode === 'reset'
          ? 'Password reset completed. Please sign in.'
          : 'Account enrollment completed. Please sign in.'

      switchMode('login')
      setSuccessMsg(message)

    } catch {
      // Errors are provided by AuthContext.
    }
  }

  const titles: Record<AuthMode, string> = {
    login: 'Sign In',
    forgot: 'Reset Access',
    reset: 'Set New Password',
    enrollment: 'Complete Enrollment',
  }

  const buttonLabels: Record<AuthMode, string> = {
    login: 'Sign In',
    forgot: 'Request Recovery',
    reset: 'Reset Password',
    enrollment: 'Complete Enrollment',
  }

  const isCompletion =
    mode === 'reset' || mode === 'enrollment'

  const showError = localError || error

  return (
    <div
      className="overlay"
      onClick={event => {
        if (
          event.target === event.currentTarget &&
          !isLoading
        ) {
          onClose()
        }
      }}
    >
      <div
        ref={dialogRef}
        role="dialog"
        aria-modal="true"
        aria-labelledby="auth-title"
        className="animate-scale-in"
        onKeyDown={event => {
          if (event.key === 'Escape' && !isLoading) {
            onClose()
          }

          if (event.key === 'Tab') {
            const elements = Array.from(
              dialogRef.current?.querySelectorAll<HTMLElement>(
                'button, input, a[href]'
              ) ?? []
            ).filter(element => !element.matches(':disabled'))

            const first = elements[0]
            const last = elements[elements.length - 1]

            if (event.shiftKey && document.activeElement === first) {
              event.preventDefault()
              last?.focus()
            } else if (
              !event.shiftKey &&
              document.activeElement === last
            ) {
              event.preventDefault()
              first?.focus()
            }
          }
        }}
        style={{
          background: 'white',
          borderRadius: 'var(--r-xl)',
          padding: 'clamp(24px, 6vw, 48px)',
          width: 'min(440px, calc(100vw - 32px))',
          maxWidth: '100%',
          minWidth: 0,
          maxHeight: '90vh',
          overflowY: 'auto',
          boxSizing: 'border-box',
          position: 'relative',
          boxShadow: '0 40px 96px -20px rgba(28,28,30,0.28)',
        }}
      >
        <button
          type="button"
          aria-label="Close authentication dialog"
          disabled={isLoading}
          onClick={onClose}
          style={{
            position: 'absolute',
            top: 24,
            right: 28,
            background: 'none',
            border: 'none',
            fontSize: 20,
            cursor: 'pointer',
          }}
        >
          ×
        </button>

        <div
          style={{
            display: 'flex',
            justifyContent: 'center',
            marginBottom: 28,
          }}
        >
          <div
            style={{
              width: 56,
              height: 56,
              background: 'var(--forest)',
              borderRadius: 18,
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
            }}
          >
            <LogoMark />
          </div>
        </div>

        <h3
          id="auth-title"
          style={{
            textAlign: 'center',
            fontFamily: 'var(--font-display)',
            fontSize: 30,
            color: 'var(--charcoal)',
            marginBottom: 24,
          }}
        >
          {titles[mode]}
        </h3>

        {showError && (
          <div
            role="alert"
            style={{
              background: 'rgba(220,38,38,0.08)',
              color: '#dc2626',
              padding: 12,
              borderRadius: 12,
              marginBottom: 16,
              fontSize: 13,
            }}
          >
            {showError}
          </div>
        )}

        {successMsg && (
          <div
            role="status"
            style={{
              background: 'rgba(57,120,106,0.08)',
              color: 'var(--forest)',
              padding: 12,
              borderRadius: 12,
              marginBottom: 16,
              fontSize: 13,
            }}
          >
            {successMsg}
          </div>
        )}

        <form onSubmit={handleSubmit} aria-busy={isLoading}>
          <fieldset
            disabled={isLoading}
            style={{
              border: 0,
              padding: 0,
              margin: 0,
              minWidth: 0,
              display: 'flex',
              flexDirection: 'column',
              gap: 16,
            }}
          >
            {(mode === 'login' || mode === 'forgot') && (
              <div className="form-group">
                <label className="label" htmlFor="auth-email">
                  Email Address
                </label>

                <input
                  id="auth-email"
                  className="input"
                  type="email"
                  autoComplete="email"
                  maxLength={256}
                  required
                  value={email}
                  onChange={event => setEmail(event.target.value)}
                />
              </div>
            )}

            {mode === 'login' && (
              <div className="form-group">
                <label className="label" htmlFor="auth-password">
                  Password
                </label>

                <input
                  id="auth-password"
                  className="input"
                  type="password"
                  autoComplete="current-password"
                  maxLength={1024}
                  required
                  value={password}
                  onChange={event => setPassword(event.target.value)}
                />
              </div>
            )}

            {isCompletion && (
              <>
                <p style={{ fontSize: 13 }}>
                  Enter the challenge ID and token provided
                  through the authorized recovery or enrollment
                  process.
                </p>

                <div className="form-group">
                  <label className="label" htmlFor="auth-challenge">
                    Challenge ID
                  </label>

                  <input
                    id="auth-challenge"
                    className="input"
                    type="text"
                    autoComplete="off"
                    required
                    value={challengeId}
                    onChange={event =>
                      setChallengeId(event.target.value)
                    }
                  />
                </div>

                <div className="form-group">
                  <label className="label" htmlFor="auth-token">
                    Secure Token
                  </label>

                  <input
                    id="auth-token"
                    className="input"
                    type="password"
                    autoComplete="off"
                    maxLength={4096}
                    required
                    value={token}
                    onChange={event => setToken(event.target.value)}
                  />
                </div>

                <div className="form-group">
                  <label className="label" htmlFor="auth-new-password">
                    New Password
                  </label>

                  <input
                    id="auth-new-password"
                    className="input"
                    type="password"
                    autoComplete="new-password"
                    maxLength={1024}
                    required
                    value={newPassword}
                    onChange={event =>
                      setNewPassword(event.target.value)
                    }
                  />
                </div>

                <div className="form-group">
                  <label className="label" htmlFor="auth-confirm">
                    Confirm Password
                  </label>

                  <input
                    id="auth-confirm"
                    className="input"
                    type="password"
                    autoComplete="new-password"
                    maxLength={1024}
                    required
                    value={confirmPw}
                    onChange={event => setConfirmPw(event.target.value)}
                  />
                </div>
              </>
            )}

            <button
              type="submit"
              className="btn btn-forest btn-full btn-lg"
              disabled={isLoading}
              style={{ marginTop: 8, borderRadius: 22 }}
            >
              {isLoading ? 'Processing...' : buttonLabels[mode]}
            </button>

            {mode === 'login' && (
              <>
                <button
                  type="button"
                  onClick={() => switchMode('forgot')}
                  style={{ background: 'none', border: 'none', cursor: 'pointer' }}
                >
                  Forgot Password?
                </button>

                <button
                  type="button"
                  onClick={() => switchMode('enrollment')}
                  style={{ background: 'none', border: 'none', cursor: 'pointer' }}
                >
                  Complete Account Enrollment
                </button>
              </>
            )}

            {mode === 'forgot' && (
              <button
                type="button"
                onClick={() => switchMode('reset')}
                style={{ background: 'none', border: 'none', cursor: 'pointer' }}
              >
                I have recovery instructions
              </button>
            )}

            {mode !== 'login' && (
              <button
                type="button"
                onClick={() => switchMode('login')}
                style={{ background: 'none', border: 'none', cursor: 'pointer' }}
              >
                Back to Sign In
              </button>
            )}
          </fieldset>
        </form>
      </div>
    </div>
  )
}

export default AuthModal