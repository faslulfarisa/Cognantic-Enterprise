import apiClient from '../lib/api/apiClient'
import type {
  AuthUser,
  ForgotPasswordResponse,
} from '../types'

const authService = {
  login: async (
    email: string,
    password: string,
  ): Promise<void> => {
    await apiClient.post('/auth/login', {
      email,
      password,
    })
  },

  me: (): Promise<AuthUser> =>
    apiClient.get<AuthUser, AuthUser>('/auth/me'),

  logout: async (): Promise<void> => {
    await apiClient.post('/auth/logout')
  },

  forgotPassword: (
    email: string,
  ): Promise<ForgotPasswordResponse> =>
    apiClient.post<
      ForgotPasswordResponse,
      ForgotPasswordResponse
    >('/auth/forgot-password', { email }),

  resetPassword: async (
    challengeId: string,
    token: string,
    newPassword: string,
  ): Promise<void> => {
    await apiClient.post('/auth/reset-password', {
      challengeId,
      token,
      newPassword,
    })
  },

  completeEnrollment: async (
    challengeId: string,
    token: string,
    newPassword: string,
  ): Promise<void> => {
    await apiClient.post('/auth/complete-enrollment', {
      challengeId,
      token,
      newPassword,
    })
  },
}

export default authService