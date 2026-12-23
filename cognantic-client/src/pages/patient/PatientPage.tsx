import React, { useEffect, useState } from 'react'
import { useAuth } from '../../context/AuthContext'
import apiClient, {
  ApiRequestError,
} from '../../lib/api/apiClient'

interface PatientIdentity {
  id: string
  organizationId: string
  organizationName: string
}

interface PatientPortalPage {
  items: PatientIdentity[]
  nextCursor: string | null
}

type PortalResult =
  | { status: 'loading' }
  | { status: 'denied' }
  | { status: 'unavailable' }
  | { status: 'list'; data: PatientPortalPage }
  | { status: 'detail'; data: PatientIdentity }

const PatientPage: React.FC = () => {
  const { user, isAuthenticated } = useAuth()

  const [selected, setSelected] =
    useState<PatientIdentity | null>(null)

  const [cursor, setCursor] =
    useState<string | null>(null)

  const [retry, setRetry] = useState(0)

  const identityId = user?.id

  const requestKey = JSON.stringify([
    identityId,
    selected?.organizationId,
    selected?.id,
    cursor,
    retry,
  ])

  const [response, setResponse] = useState<{
    key: string
    result: PortalResult
  } | null>(null)

  useEffect(() => {
    if (!isAuthenticated || !identityId) {
      return
    }

    const controller = new AbortController()

    const loadPortal = async () => {
      try {
        let result: PortalResult

        if (selected) {
          // The backend verifies ownership of this identity.
          const detail = await apiClient.get<
            PatientIdentity,
            PatientIdentity
          >(
            `/patient/portal/${selected.organizationId}/${selected.id}`,
            {
              signal: controller.signal,
            }
          )

          result = {
            status: 'detail',
            data: detail,
          }
        } else {
          // The backend derives the user from the session.
          const page = await apiClient.get<
            PatientPortalPage,
            PatientPortalPage
          >('/patient/portal', {
            params: {
              limit: 20,
              ...(cursor ? { afterId: cursor } : {}),
            },
            signal: controller.signal,
          })

          result = {
            status: 'list',
            data: page,
          }
        }

        if (!controller.signal.aborted) {
          setResponse({
            key: requestKey,
            result,
          })
        }
      } catch (error) {
        if (controller.signal.aborted) return

        const status =
          error instanceof ApiRequestError
            ? error.status
            : undefined

        setResponse({
          key: requestKey,
          result: {
            status:
              status === 401 ||
                status === 403 ||
                status === 404
                ? 'denied'
                : 'unavailable',
          },
        })
      }
    }

    void loadPortal()

    return () => controller.abort()
  }, [
    isAuthenticated,
    identityId,
    selected,
    cursor,
    requestKey,
  ])

  // Prevent displaying stale results from a previous request.
  const result: PortalResult =
    response?.key === requestKey
      ? response.result
      : { status: 'loading' }

  if (!isAuthenticated || !user) {
    return (
      <section style={{ padding: 24 }}>
        <h2>Sign in required</h2>
        <p>Please sign in to access your patient portal.</p>
      </section>
    )
  }

  return (
    <section
      style={{
        maxWidth: 1000,
        margin: '40px auto',
        padding: 24,
      }}
    >
      <h1>Patient Portal</h1>

      <p style={{ marginBottom: 24 }}>
        Welcome, {user.name}
      </p>

      {selected && (
        <button
          className="btn btn-outline"
          onClick={() => setSelected(null)}
          style={{ marginBottom: 20 }}
        >
          Back to My Clinics
        </button>
      )}

      {result.status === 'loading' && (
        <p role="status">Loading your patient portal...</p>
      )}

      {result.status === 'denied' && (
        <p role="alert">
          You do not have access to the requested
          patient portal information.
        </p>
      )}

      {result.status === 'unavailable' && (
        <div role="alert">
          <p>Patient portal is currently unavailable.</p>

          <button
            className="btn btn-forest"
            onClick={() => setRetry(value => value + 1)}
          >
            Retry
          </button>
        </div>
      )}

      {result.status === 'list' && (
        <>
          <h2>My Clinics</h2>

          {result.data.items.length === 0 && (
            <p>No authorized clinic identities are available.</p>
          )}

          <div
            style={{
              display: 'grid',
              gap: 16,
              marginTop: 20,
            }}
          >
            {result.data.items.map(identity => (
              <div
                key={identity.id}
                style={{
                  background: 'white',
                  border: '1px solid var(--n-200)',
                  borderRadius: 16,
                  padding: 24,
                }}
              >
                <h3>{identity.organizationName}</h3>

                <button
                  className="btn btn-forest"
                  onClick={() => setSelected(identity)}
                  style={{ marginTop: 16 }}
                >
                  Open Portal
                </button>
              </div>
            ))}
          </div>

          {result.data.nextCursor && (
            <button
              className="btn btn-outline"
              onClick={() =>
                setCursor(result.data.nextCursor)
              }
              style={{ marginTop: 20 }}
            >
              Next Page
            </button>
          )}

          {cursor && (
            <button
              className="btn btn-outline"
              onClick={() => setCursor(null)}
              style={{ margin: 8 }}
            >
              First Page
            </button>
          )}
        </>
      )}

      {result.status === 'detail' && (
        <div
          style={{
            background: 'white',
            borderRadius: 16,
            padding: 24,
            border: '1px solid var(--n-200)',
          }}
        >
          <h2>{result.data.organizationName}</h2>

          <p style={{ marginTop: 12 }}>
            Your patient portal identity
          </p>

          <p>Reference: {result.data.id}</p>
        </div>
      )}
    </section>
  )
}

export default PatientPage