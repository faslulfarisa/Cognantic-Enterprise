import axios, {
  type AxiosResponse,
  type InternalAxiosRequestConfig,
} from 'axios'

export interface ApiResult<T = unknown> {
  isSuccess: boolean
  data: T
  message?: string
  error?: string
}

export class ApiRequestError extends Error {
  constructor(message: string, public readonly status?: number) {
    super(message)
    this.name = 'ApiRequestError'
  }
}

export const SESSION_INVALID_EVENT = 'cognantic:session-invalid'

const API_BASE = '/api/v1'

const apiClient = axios.create({
  baseURL: API_BASE,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
})

// Obtain the anti-forgery token for the current browser session.
async function getCsrfToken(): Promise<string> {
  const response = await fetch(`${API_BASE}/auth/csrf`, {
    method: 'GET',
    credentials: 'same-origin',
    cache: 'no-store',
    redirect: 'error',
  })

  if (!response.ok) {
    throw new ApiRequestError(
      'Unable to obtain security token.',
      response.status,
    )
  }

  const data = (await response.json()) as {
    requestToken?: string
  }

  if (!data.requestToken) {
    throw new ApiRequestError('Security token is unavailable.')
  }

  return data.requestToken
}

// Use same-origin cookie authentication and protect mutations.
apiClient.interceptors.request.use(
  async (config: InternalAxiosRequestConfig) => {
    const url = config.url ?? ''

    if (
      config.baseURL !== API_BASE ||
      /^(?:[a-z][a-z0-9+.-]*:|\/\/)/i.test(url)
    ) {
      throw new ApiRequestError(
        'External API requests are not permitted.',
      )
    }

    const method = (config.method ?? 'get').toLowerCase()

    if (!['get', 'head', 'options', 'trace'].includes(method)) {
      const token = await getCsrfToken()
      config.headers.set('X-CSRF-TOKEN', token)
    }

    return config
  },
)

// Preserve support for existing response envelopes.
apiClient.interceptors.response.use(
  (response: AxiosResponse) => {
    const payload = response.data

    if (
      payload &&
      typeof payload === 'object' &&
      typeof payload.isSuccess === 'boolean'
    ) {
      if (!payload.isSuccess) {
        return Promise.reject(
          new ApiRequestError(
            payload.error ?? payload.message ?? 'Request failed.',
            response.status,
          ),
        )
      }

      return payload.data as any
    }

    return payload as any
  },

  (error: unknown) => {
    if (error instanceof ApiRequestError) {
      return Promise.reject(error)
    }

    if (!axios.isAxiosError<ApiResult>(error)) {
      return Promise.reject(
        new ApiRequestError('An unexpected error occurred.'),
      )
    }

    const status = error.response?.status
    const path = error.config?.url?.toLowerCase() ?? ''

    if (
      status === 401 &&
      path !== '/auth/login' &&
      path !== '/auth/me'
    ) {
      window.dispatchEvent(new Event(SESSION_INVALID_EVENT))
    }

    const message =
      error.response?.data?.error ??
      error.response?.data?.message ??
      error.message ??
      'Request failed.'

    return Promise.reject(
      new ApiRequestError(message, status),
    )
  },
)

export default apiClient