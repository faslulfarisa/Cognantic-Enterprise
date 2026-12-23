import React, {
  createContext,
  useContext,
  useState,
  useCallback,
  useEffect,
  useRef,
} from 'react'

import authService from '../services/AuthService'

import {
  ApiRequestError,
  SESSION_INVALID_EVENT,
} from '../lib/api/apiClient'

import type {
  AuthUser,
  ForgotPasswordResponse,
} from '../types'

type SessionStatus =
  | 'checking'
  | 'authenticated'
  | 'anonymous'
  | 'unavailable'

interface AuthState {
  user: AuthUser | null
  isLoading: boolean
  error: string | null
  sessionStatus: SessionStatus
}

interface AuthContextValue extends AuthState {
  isAuthenticated: boolean

  refreshIdentity: () => Promise<void>

  login: (
    email: string,
    password: string,
  ) => Promise<AuthUser>

  logout: () => Promise<void>

  forgotPassword: (
    email: string,
  ) => Promise<ForgotPasswordResponse>

  resetPassword: (
    challengeId: string,
    token: string,
    newPassword: string,
  ) => Promise<void>

  completeEnrollment: (
    challengeId: string,
    token: string,
    newPassword: string,
  ) => Promise<void>

  clearError: () => void
}

const AuthContext =
  createContext<AuthContextValue | null>(null)

// Remove obsolete authentication storage.
// Never restore authentication from browser storage.
function clearLegacyAuthData() {
  const keys = [
    'cognantic_token',
    'cognantic_user',
    'userId',
    'patientId',
    'clinicianId',
  ]

  try {
    keys.forEach(key => localStorage.removeItem(key))
  } catch {
    // Browser storage is not required for authentication.
  }
}

async function readIdentity(): Promise<AuthUser> {
  const user = await authService.me()

  if (
    !user ||
    typeof user.id !== 'string' ||
    typeof user.name !== 'string' ||
    typeof user.email !== 'string' ||
    !Array.isArray(user.grants)
  ) {
    throw new Error('Invalid identity response.')
  }

  return user
}

export const AuthProvider: React.FC<{
  children: React.ReactNode
}> = ({ children }) => {
  const [state, setState] = useState<AuthState>({
    user: null,
    isLoading: true,
    error: null,
    sessionStatus: 'checking',
  })

  const requestVersion = useRef(0)
  const actionInProgress = useRef(false)

  const refreshIdentity = useCallback(async () => {
    if (actionInProgress.current) return

    const version = ++requestVersion.current

    setState({
      user: null,
      isLoading: true,
      error: null,
      sessionStatus: 'checking',
    })

    try {
      const user = await readIdentity()

      if (version !== requestVersion.current) return

      setState({
        user,
        isLoading: false,
        error: null,
        sessionStatus: 'authenticated',
      })
    } catch (err) {
      if (version !== requestVersion.current) return

      const unauthorized =
        err instanceof ApiRequestError &&
        err.status === 401

      setState({
        user: null,
        isLoading: false,
        error: unauthorized
          ? null
          : 'Unable to verify your session. Please retry.',
        sessionStatus: unauthorized
          ? 'anonymous'
          : 'unavailable',
      })
    }
  }, [])

  useEffect(() => {
    clearLegacyAuthData()

    void refreshIdentity()

    const onSessionInvalid = () => {
      if (actionInProgress.current) return

      ++requestVersion.current

      setState({
        user: null,
        isLoading: false,
        error: 'Your session is no longer valid. Please sign in.',
        sessionStatus: 'anonymous',
      })
    }

    const onFocus = () => {
      void refreshIdentity()
    }

    window.addEventListener(
      SESSION_INVALID_EVENT,
      onSessionInvalid,
    )

    window.addEventListener('focus', onFocus)

    return () => {
      ++requestVersion.current

      window.removeEventListener(
        SESSION_INVALID_EVENT,
        onSessionInvalid,
      )

      window.removeEventListener('focus', onFocus)
    }
  }, [refreshIdentity])

  const runAction = useCallback(
    async <T,>(operation: () => Promise<T>): Promise<T> => {
      if (actionInProgress.current) {
        throw new Error(
          'An authentication request is already in progress.',
        )
      }

      actionInProgress.current = true
      ++requestVersion.current

      setState(s => ({
        ...s,
        isLoading: true,
        error: null,
      }))

      try {
        return await operation()
      } catch (err) {
        setState(s => ({
          ...s,
          error:
            err instanceof Error
              ? err.message
              : 'Authentication request failed.',
        }))

        throw err
      } finally {
        actionInProgress.current = false

        setState(s => ({
          ...s,
          isLoading: false,
        }))
      }
    },
    [],
  )

  const login = useCallback(
    async (
      email: string,
      password: string,
    ): Promise<AuthUser> => {
      return runAction(async () => {
        setState(s => ({
          ...s,
          user: null,
          sessionStatus: 'checking',
        }))

        try {
          await authService.login(email, password)

          const user = await readIdentity()

          clearLegacyAuthData()

          setState({
            user,
            isLoading: false,
            error: null,
            sessionStatus: 'authenticated',
          })

          return user
        } catch (err) {
          const denied =
            err instanceof ApiRequestError &&
            [400, 401, 429].includes(err.status ?? 0)

          setState(s => ({
            ...s,
            user: null,
            sessionStatus: denied
              ? 'anonymous'
              : 'unavailable',
          }))

          throw err
        }
      })
    },
    [runAction],
  )

  const logout = useCallback(async () => {
    await runAction(async () => {
      setState(s => ({
        ...s,
        user: null,
        sessionStatus: 'checking',
      }))

      try {
        await authService.logout()
      } catch (err) {
        if (
          !(err instanceof ApiRequestError) ||
          err.status !== 401
        ) {
          setState(s => ({
            ...s,
            user: null,
            sessionStatus: 'unavailable',
          }))

          throw new Error(
            'Server logout could not be confirmed. Please retry.',
          )
        }
      }

      clearLegacyAuthData()

      setState({
        user: null,
        isLoading: false,
        error: null,
        sessionStatus: 'anonymous',
      })
    })
  }, [runAction])

  const forgotPassword = useCallback(
    (email: string) =>
      runAction(() => authService.forgotPassword(email)),
    [runAction],
  )

  const resetPassword = useCallback(
    async (
      challengeId: string,
      token: string,
      newPassword: string,
    ) => {
      await runAction(() =>
        authService.resetPassword(
          challengeId,
          token,
          newPassword,
        ),
      )

      await refreshIdentity()
    },
    [runAction, refreshIdentity],
  )

  const completeEnrollment = useCallback(
    async (
      challengeId: string,
      token: string,
      newPassword: string,
    ) => {
      await runAction(() =>
        authService.completeEnrollment(
          challengeId,
          token,
          newPassword,
        ),
      )

      await refreshIdentity()
    },
    [runAction, refreshIdentity],
  )

  const clearError = useCallback(() => {
    setState(s => ({ ...s, error: null }))
  }, [])

  return (
    <AuthContext.Provider
      value={{
        ...state,
        isAuthenticated:
          state.sessionStatus === 'authenticated' &&
          state.user !== null,
        refreshIdentity,
        login,
        logout,
        forgotPassword,
        resetPassword,
        completeEnrollment,
        clearError,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)

  if (!ctx) {
    throw new Error(
      'useAuth must be used inside <AuthProvider>',
    )
  }

  return ctx
}