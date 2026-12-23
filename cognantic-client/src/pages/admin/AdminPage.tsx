import React, { useEffect, useState } from 'react'
import adminService from '../../services/AdminService'
import type {
  OrganizationResponse,
  BranchResponse,
  DepartmentResponse,
  ClinicianAssignmentResponse,
  ClinicServiceResponse,
} from '../../services/AdminService'
import { useAuth } from '../../context/AuthContext'
import { ApiRequestError } from '../../lib/api/apiClient'
import type { StaffGrant } from '../../types'

type Tab =
  | 'organizations'
  | 'branches'
  | 'departments'
  | 'assignments'
  | 'services'

type Resource =
  | OrganizationResponse
  | BranchResponse
  | DepartmentResponse
  | ClinicianAssignmentResponse
  | ClinicServiceResponse

type ListResult =
  | { status: 'denied' }
  | { status: 'unavailable' }
  | {
    status: 'ready'
    items: Resource[]
    nextCursor: string | null
  }

type Editor =
  | {
    kind:
    | 'create-branch'
    | 'create-department'
    | 'create-assignment'
    | 'create-service'
  }
  | {
    kind:
    | 'update-organization'
    | 'update-branch'
    | 'update-department'
    | 'update-service'
    id: string
    rowVersion: string
  }
  | {
    kind: 'retire-assignment'
    id: string
    rowVersion: string
    clinicianProfileId: string
  }
function getErrorStatus(error: unknown): number | undefined {
  return error instanceof ApiRequestError
    ? error.status
    : undefined
}

const AdminWorkspace: React.FC<{
  grants: StaffGrant[]
}> = ({ grants }) => {

  const organizationAdminIds = new Set(
    grants
      .filter(g => g.role === 1 && g.branchId === null)
      .map(g => g.organizationId)
  )

  const organizationIds = Array.from(
    new Set(grants.map(g => g.organizationId))
  )

  const [tab, setTab] = useState<Tab>(
    organizationAdminIds.size > 0
      ? 'organizations'
      : 'branches'
  )

  const [organizationId, setOrganizationId] =
    useState(organizationIds[0] ?? '')


  const [branchId, setBranchId] = useState('')
  const [branchName, setBranchName] = useState('')
  const [cursor, setCursor] = useState<string | null>(null)
  const [revision, setRevision] = useState(0)

  const [editor, setEditor] = useState<Editor | null>(null)
  const [name, setName] = useState('')
  const [serviceDepartmentId, setServiceDepartmentId] = useState('')

  const [servicePublished, setServicePublished] = useState(false)

  const [serviceDepartments, setServiceDepartments] = useState<DepartmentResponse[]>([])
  const [busy, setBusy] = useState(false)

  const [message, setMessage] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  const [organizationNames, setOrganizationNames] =
    useState<Record<string, string>>({})

  const requestKey = JSON.stringify([
    tab,
    organizationId,
    branchId,
    cursor,
    revision,
  ])

  const [response, setResponse] = useState<{
    key: string
    result: ListResult
  } | null>(null)

  // Load only server-authorized records.
  useEffect(() => {
    const controller = new AbortController()

    const load = async () => {
      try {
        const page =
          tab === 'organizations'
            ? await adminService.getOrganizations(
              cursor,
              controller.signal
            )
            : tab === 'branches'
              ? await adminService.getBranches(
                organizationId,
                cursor,
                controller.signal
              )
              : tab === 'departments'
                ? await adminService.getDepartments(
                  organizationId,
                  branchId,
                  cursor,
                  controller.signal
                )
                : tab === 'assignments'
  ? await adminService.getClinicianAssignments(
      organizationId,
      branchId,
      cursor,
      controller.signal
    )
  : await adminService.getClinicServices(
      organizationId,
      branchId,
      cursor,
      controller.signal
    )

if (controller.signal.aborted) return

if (tab === 'organizations') {
  setOrganizationNames(previous => {
    const updated = { ...previous }

    page.items.forEach(item => {
      if ('name' in item) {
        updated[item.id] = item.name
      }
    })

    return updated
  })
}

setResponse({
  key: requestKey,
  result: {
    status: 'ready',
    items: page.items,
    nextCursor: page.nextCursor,
  },
})
      } catch (failure) {
  if (controller.signal.aborted) return

  const status = getErrorStatus(failure)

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

void load()

return () => controller.abort()
  }, [tab, organizationId, branchId, cursor, requestKey])
const result =
  response?.key === requestKey
    ? response.result
    : null

const refresh = () => {
  setRevision(value => value + 1)
}

const changeTab = (nextTab: Tab) => {
  setEditor(null)
  setCursor(null)
  setMessage(null)
  setError(null)
  setTab(nextTab)
  refresh()
}


const openBranches = (id: string) => {
  setOrganizationId(id)
  setBranchId('')
  setBranchName('')
  changeTab('branches')
}

const openDepartments = (id: string, name: string) => {
  setBranchId(id)
  setBranchName(name)
  changeTab('departments')
}
const openAssignments = (id: string, name: string) => {
  setBranchId(id)
  setBranchName(name)
  changeTab('assignments')
}
const openServices = (id: string, name: string) => {
  setBranchId(id)
  setBranchName(name)
  changeTab('services')
}

const loadServiceDepartments = async () => {
  const items: DepartmentResponse[] = []
  const seenCursors = new Set<string>()

  let afterId: string | null = null

  do {
    const page = await adminService.getDepartments(
      organizationId,
      branchId,
      afterId
    )

    items.push(...page.items)

    afterId = page.nextCursor

    if (afterId) {
      if (seenCursors.has(afterId)) {
        throw new Error('Invalid department pagination.')
      }

      seenCursors.add(afterId)

    }
  } while (afterId)

  setServiceDepartments(items)
}
// Retrieve current details before editing.
const openEditor = async (id: string) => {
  if (tab === 'assignments') return

  setBusy(true)
  setEditor(null)
  setError(null)
  setMessage(null)

  try {
    if (tab === 'services') {
  const service = await adminService.getClinicService(
    organizationId,
    branchId,
    id
  )

  await loadServiceDepartments()

  setName(service.name)
  setServiceDepartmentId(service.departmentId ?? '')
  setServicePublished(service.isPublished)

  setEditor({
    kind: 'update-service',
    id: service.id,
    rowVersion: service.rowVersion,
  })

  return
}
    const resource =
      tab === 'organizations'
        ? await adminService.getOrganization(id)
        : tab === 'branches'
          ? await adminService.getBranch(
            organizationId,
            id
          )
          : await adminService.getDepartment(
            organizationId,
            branchId,
            id
          )

    setName(resource.name)

    setEditor({
      kind:
        tab === 'organizations'
          ? 'update-organization'
          : tab === 'branches'
            ? 'update-branch'
            : 'update-department',
      id: resource.id,
      rowVersion: resource.rowVersion,
    })
  } catch (failure) {
    const status = getErrorStatus(failure)

    setError(
      status === 401 ||
        status === 403 ||
        status === 404
        ? 'Access denied.'
        : 'Unable to retrieve current details.'
    )

    refresh()
  } finally {
    setBusy(false)
  }
}

const openCreateBranch = () => {
  setError(null)
  setMessage(null)
  setName('')
  setEditor({ kind: 'create-branch' })
}
const openCreateDepartment = () => {
  setError(null)
  setMessage(null)
  setName('')
  setEditor({ kind: 'create-department' })
}
const openCreateAssignment = () => {
  setError(null)
  setMessage(null)
  setName('')
  setEditor({ kind: 'create-assignment' })
}
const openCreateService = async () => {
  if (busy) return

  setBusy(true)
  setEditor(null)
  setError(null)
  setMessage(null)

  try {
    await loadServiceDepartments()

    setName('')
    setServiceDepartmentId('')
    setServicePublished(false)

    setEditor({ kind: 'create-service' })

  } catch (failure) {
    const status = getErrorStatus(failure)

    setError(
      status === 401 ||
      status === 403 ||
      status === 404
        ? 'Access denied.'
        : 'Unable to load authorized departments.'
    )

    refresh()
  } finally {
    setBusy(false)
  }
}
const openRetireAssignment = async (id: string) => {
  setBusy(true)
  setEditor(null)
  setError(null)
  setMessage(null)

  try {
    const assignment =
      await adminService.getClinicianAssignment(
        organizationId,
        branchId,
        id
      )

    if (!assignment.isActive) {
      setError('This assignment is already inactive.')
      refresh()
      return
    }

    setEditor({
      kind: 'retire-assignment',
      id: assignment.id,
      rowVersion: assignment.rowVersion,
      clinicianProfileId: assignment.clinicianProfileId,
    })

  } catch (failure) {
    const status = getErrorStatus(failure)

    setError(
      status === 401 ||
        status === 403 ||
        status === 404
        ? 'Access denied.'
        : 'Unable to retrieve the clinician assignment.'
    )

    refresh()
  } finally {
    setBusy(false)
  }
}

// Save through the P01 secured endpoints.
const save = async (event: React.FormEvent) => {
  event.preventDefault()

  if (!editor || busy) return

  const value = name.trim()

  if (editor.kind === 'create-assignment') {
    const validId =
      /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/

    if (!validId.test(value)) {
      setError('Enter a valid clinician profile ID.')
      return
    }
  } else if (
    editor.kind !== 'retire-assignment' &&
    (!value || value.length > 150)
  ) {
    setError('Enter a valid name of up to 150 characters.')
    return
  }

  setBusy(true)
  setError(null)
  setMessage(null)

  try {
    switch (editor.kind) {
      case 'create-branch':
        await adminService.createBranch(
          organizationId,
          value
        )

        setMessage('Branch created successfully.')
        break

      case 'update-organization':
        await adminService.updateOrganization(
          editor.id,
          value,
          editor.rowVersion
        )

        setMessage('Organization updated successfully.')
        break

      case 'update-branch':
        await adminService.updateBranch(
          organizationId,
          editor.id,
          value,
          editor.rowVersion
        )

        setMessage('Branch updated successfully.')
        break
      case 'create-department':
        await adminService.createDepartment(
          organizationId,
          branchId,
          value
        )

        setMessage('Department created successfully.')
        break

      case 'update-department':
        await adminService.updateDepartment(
          organizationId,
          branchId,
          editor.id,
          value,
          editor.rowVersion
        )

        setMessage('Department updated successfully.')
        break
      case 'create-assignment':
        await adminService.createClinicianAssignment(
          organizationId,
          branchId,
          value
        )

        setMessage('Clinician assignment created successfully.')
        break

      case 'retire-assignment':
        await adminService.retireClinicianAssignment(
          organizationId,
          branchId,
          editor.id,
          editor.rowVersion
        )
setMessage('Clinician assignment retired successfully.')
break

case 'create-service':
  await adminService.createClinicService(
    organizationId,
    branchId,
    value,
    serviceDepartmentId || null,
    servicePublished
  )

  setMessage('Clinic service created successfully.')
  break

case 'update-service':
  await adminService.updateClinicService(
    organizationId,
    branchId,
    editor.id,
    value,
    serviceDepartmentId || null,
    servicePublished,
    editor.rowVersion
  )

  setMessage('Clinic service updated successfully.')
  break
}
    setEditor(null)
    setCursor(null)
    refresh()

  } catch (failure) {
    const status = getErrorStatus(failure)

    if (status === 409) {
      setError(
        'The record already exists or has changed. Review the refreshed records before retrying.'
      )

      setEditor(null)
      refresh()
    } else if (
      status === 401 ||
      status === 403 ||
      status === 404
    ) {
      setError('You are not authorized to perform this action.')
      setEditor(null)
      refresh()
    } else if (status === 400) {
      setError('The submitted details are invalid.')
    } else {
      setError(
        'The save could not be confirmed. Check the refreshed records before retrying.'
      )

      setEditor(null)
      refresh()
    }
  } finally {
    setBusy(false)
  }
}

return (
  <div className="page animate-fade-up">
    <h1>Clinic Administration</h1>

    <div
      className="tab-nav"
      style={{ flexWrap: 'wrap', margin: '24px 0' }}
    >
      {organizationAdminIds.size > 0 && (
        <button
          className={`tab-btn ${tab === 'organizations' ? 'active' : ''
            }`}
          aria-pressed={tab === 'organizations'}
          disabled={busy}
          onClick={() => changeTab('organizations')}
        >
          Organizations
        </button>
      )}

      <button
        className={`tab-btn ${tab === 'branches' ? 'active' : ''
          }`}
        aria-pressed={tab === 'branches'}
        disabled={busy}
        onClick={() => changeTab('branches')}
      >
        Branches
      </button>
      <button
        className={`tab-btn ${tab === 'departments' ? 'active' : ''
          }`}
        aria-pressed={tab === 'departments'}
        disabled={busy || !branchId}
        onClick={() => changeTab('departments')}
      >
        Departments
      </button>
      <button
        className={`tab-btn ${tab === 'assignments' ? 'active' : ''
          }`}
        aria-pressed={tab === 'assignments'}
        disabled={busy || !branchId}
        onClick={() => changeTab('assignments')}
      >
        Clinician Assignments
      </button>
      <button
  className={`tab-btn ${
    tab === 'services' ? 'active' : ''
  }`}
  aria-pressed={tab === 'services'}
  disabled={busy || !branchId}
  onClick={() => changeTab('services')}
>
  Clinic Services
</button>
    </div>

    {error && (
      <p
        role="alert"
        style={{ color: '#dc2626', marginBottom: 16 }}
      >
        {error}
      </p>
    )}

    {message && (
      <p
        role="status"
        style={{ color: 'var(--forest)', marginBottom: 16 }}
      >
        {message}
      </p>
    )}

    {tab === 'branches' && (
      <div
        className="card"
        style={{ padding: 24, marginBottom: 24 }}
      >
        <div className="form-group">
          <label
            className="label"
            htmlFor="organization-select"
          >
            Organization
          </label>

          <select
            id="organization-select"
            className="input"
            value={organizationId}
            disabled={busy}
            onChange={event => {
              setOrganizationId(event.target.value)
              setBranchId('')
              setBranchName('')
              setCursor(null)
              setEditor(null)
              setError(null)
              setMessage(null)
            }}
          >
            {organizationIds.map(id => (
              <option key={id} value={id}>
                {organizationNames[id] ?? id}
              </option>
            ))}
          </select>
        </div>

        {organizationAdminIds.has(organizationId) &&
          result?.status === 'ready' && (
            <button
              className="btn btn-forest"
              disabled={busy}
              onClick={openCreateBranch}
              style={{ marginTop: 16 }}
            >
              + Create Branch
            </button>
          )}
      </div>
    )}
    {tab === 'departments' && (
      <div
        className="card"
        style={{ padding: 24, marginBottom: 24 }}
      >
        <h3>Branch: {branchName}</h3>

        <button
          className="btn btn-outline"
          disabled={busy}
          onClick={() => changeTab('branches')}
          style={{ marginTop: 16 }}
        >
          Back to Branches
        </button>

        {result?.status === 'ready' && (
          <button
            className="btn btn-forest"
            disabled={busy}
            onClick={openCreateDepartment}
            style={{ margin: 8 }}
          >
            + Create Department
          </button>
        )}
      </div>
    )}
    {tab === 'assignments' && (
      <div
        className="card"
        style={{ padding: 24, marginBottom: 24 }}
      >
        <h3>Branch: {branchName}</h3>

        <button
          className="btn btn-outline"
          disabled={busy}
          onClick={() => changeTab('branches')}
          style={{ marginTop: 16 }}
        >
          Back to Branches
        </button>

        {result?.status === 'ready' && (
          <button
            className="btn btn-forest"
            disabled={busy}
            onClick={openCreateAssignment}
            style={{ margin: 8 }}
          >
            + Assign Clinician
          </button>
        )}
      </div>
    )}
    {tab === 'services' && (
  <div
    className="card"
    style={{ padding: 24, marginBottom: 24 }}
  >
    <h3>Branch: {branchName}</h3>

    <button
      className="btn btn-outline"
      disabled={busy}
      onClick={() => changeTab('branches')}
      style={{ marginTop: 16 }}
    >
      Back to Branches
    </button>

    {result?.status === 'ready' && (
      <button
        className="btn btn-forest"
        disabled={busy}
        onClick={() => void openCreateService()}
        style={{ margin: 8 }}
      >
        + Create Clinic Service
      </button>
    )}
  </div>
)}
    {editor && (
      <form
        className="card"
        onSubmit={save}
        style={{ padding: 24, marginBottom: 24 }}
        aria-busy={busy}
      >
        <h3 style={{ marginBottom: 20 }}>
          {editor.kind === 'create-branch'
            ? 'Create Branch'
            : editor.kind === 'update-organization'
              ? 'Edit Organization'
              : editor.kind === 'update-branch'
                ? 'Edit Branch'
                : editor.kind === 'create-department'
                  ? 'Create Department'
                  : editor.kind === 'update-department'
                    ? 'Edit Department'
                   : editor.kind === 'create-assignment'
    ? 'Assign Clinician'
    : editor.kind === 'create-service'
      ? 'Create Clinic Service'
      : editor.kind === 'update-service'
        ? 'Edit Clinic Service'
        : 'Retire Clinician Assignment'}
        </h3>

        {editor.kind === 'retire-assignment' ? (
          <div>
            <p>Retire the assignment for this clinician?</p>

            <p style={{ margin: '12px 0', overflowWrap: 'anywhere' }}>
              Clinician profile: {editor.clinicianProfileId}
            </p>

            <p>
              The assignment history will be preserved.
            </p>
          </div>
        ) : (
          <div className="form-group">
            <label
              className="label"
              htmlFor="resource-name"
            >
              {editor.kind === 'create-assignment'
                ? 'Clinician Profile ID'
                : 'Name'}
            </label>

            <input
              id="resource-name"
              className="input"
              type="text"
              maxLength={
                editor.kind === 'create-assignment' ? 36 : 150
              }
              required
              disabled={busy}
              value={name}
              onChange={event => setName(event.target.value)}
            />

            {editor.kind === 'create-assignment' && (
              <p style={{ fontSize: 12, marginTop: 8 }}>
                Enter an existing clinician profile ID provided
                through the authorized provisioning process.
              </p>
            )}
          </div>
        )}
        {(editor.kind === 'create-service' ||
  editor.kind === 'update-service') && (
  <>
    <div
      className="form-group"
      style={{ marginTop: 16 }}
    >
      <label
        className="label"
        htmlFor="service-department"
      >
        Department
      </label>

      <select
        id="service-department"
        className="input"
        value={serviceDepartmentId}
        disabled={busy}
        onChange={event =>
          setServiceDepartmentId(event.target.value)
        }
      >
        <option value="">No department</option>

        {serviceDepartmentId &&
          !serviceDepartments.some(
            department =>
              department.id === serviceDepartmentId
          ) && (
            <option value={serviceDepartmentId}>
              Current department: {serviceDepartmentId}
            </option>
          )}

        {serviceDepartments.map(department => (
          <option
            key={department.id}
            value={department.id}
          >
            {department.name}
          </option>
        ))}
      </select>
    </div>

    <label
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 10,
        marginTop: 16,
      }}
    >
      <input
        type="checkbox"
        checked={servicePublished}
        disabled={busy}
        onChange={event =>
          setServicePublished(event.target.checked)
        }
      />

      Published
    </label>
  </>
)}

        <div
          style={{
            display: 'flex',
            gap: 12,
            flexWrap: 'wrap',
            marginTop: 20,
          }}
        >
          <button
            type="submit"
            className="btn btn-forest"
            disabled={busy}
          >
            {busy
              ? 'Saving...'
              : editor.kind === 'retire-assignment'
                ? 'Confirm Retirement'
                : 'Save'}
          </button>

          <button
            type="button"
            className="btn btn-outline"
            disabled={busy}
            onClick={() => setEditor(null)}
          >
            Cancel
          </button>
        </div>
      </form>
    )}

    {!result && (
      <p role="status">Loading authorized records...</p>
    )}

    {busy && !editor && (
      <p role="status">Loading current details...</p>
    )}

    {result?.status === 'denied' && (
      <p role="alert">
        Access denied for the requested administration scope.
      </p>
    )}

    {result?.status === 'unavailable' && (
      <div role="alert">
        <p>Administration service is currently unavailable.</p>

        <button
          className="btn btn-outline"
          onClick={refresh}
        >
          Retry
        </button>
      </div>
    )}

    {result?.status === 'ready' && (
      <>
        <h2>
  {tab === 'organizations'
    ? 'Manage Organizations'
    : tab === 'branches'
      ? 'Manage Branches'
      : tab === 'departments'
        ? 'Manage Departments'
        : tab === 'assignments'
          ? 'Manage Clinician Assignments'
          : 'Manage Clinic Services'}
</h2>

        {result.items.length === 0 && (
          <p style={{ margin: '20px 0' }}>
            No authorized records found.
          </p>
        )}

        <div
          style={{
            display: 'grid',
            gap: 16,
            marginTop: 20,
          }}
        >
          {result.items.map(item => (
            <div
              className="card"
              key={item.id}
              style={{
                padding: 24,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                flexWrap: 'wrap',
                gap: 16,
              }}
            >
              {'clinicianProfileId' in item ? (
                <>
                  <div style={{ overflowWrap: 'anywhere' }}>
                    <h3>Clinician Assignment</h3>

                    <p>
                      Profile: {item.clinicianProfileId}
                    </p>

                    <p>
                      Status: {item.isActive ? 'Active' : 'Inactive'}
                    </p>

                    <p>Effective from: {item.effectiveFromUtc}</p>

                    {item.effectiveToUtc && (
                      <p>Effective to: {item.effectiveToUtc}</p>
                    )}
                  </div>

                  {item.isActive && (
                    <button
                      className="btn btn-outline"
                      disabled={busy}
                      onClick={() =>
                        void openRetireAssignment(item.id)
                      }
                    >
                      Retire Assignment
                    </button>
                  )}
                </>
              ) : (
                <>
                  <h3>{item.name}</h3>
                  {'isPublished' in item && (
  <p>
    Publication status:{' '}
    {item.isPublished ? 'Published' : 'Unpublished'}
  </p>
)}

                  <div
                    style={{
                      display: 'flex',
                      gap: 10,
                      flexWrap: 'wrap',
                    }}
                  >
                    <button
                      className="btn btn-outline"
                      disabled={busy}
                      onClick={() => void openEditor(item.id)}
                    >
                      Edit
                    </button>

                    {tab === 'organizations' && (
                      <button
                        className="btn btn-forest"
                        disabled={busy}
                        onClick={() => openBranches(item.id)}
                      >
                        Manage Branches
                      </button>
                    )}

                    {tab === 'branches' && (
                      <>
                        <button
                          className="btn btn-forest"
                          disabled={busy}
                          onClick={() =>
                            openDepartments(item.id, item.name)
                          }
                        >
                          Manage Departments
                        </button>

                        <button
                          className="btn btn-outline"
                          disabled={busy}
                          onClick={() =>
                            openAssignments(item.id, item.name)
                          }
                        >
                          Manage Clinician Assignments
                        </button>
                        <button
  className="btn btn-outline"
  disabled={busy}
  onClick={() =>
    openServices(item.id, item.name)
  }
>
  Manage Clinic Services
</button>
                      </>
                    )}
                  </div>
                </>
              )}
            </div>
          ))}
        </div>

        {result.nextCursor && (
          <button
            className="btn btn-outline"
            disabled={busy}
            onClick={() => {
              setEditor(null)
              setCursor(result.nextCursor)
            }}
            style={{ marginTop: 20 }}
          >
            Next Page
          </button>
        )}

        {cursor && (
          <button
            className="btn btn-outline"
            disabled={busy}
            onClick={() => {
              setEditor(null)
              setCursor(null)
            }}
            style={{ margin: 8 }}
          >
            First Page
          </button>
        )}
      </>
    )}
  </div>
)
}

const AdminPage: React.FC = () => {
  const { user, isAuthenticated } = useAuth()

  const grants = user?.grants.filter(grant =>
    (grant.role === 1 && grant.branchId === null) ||
    (grant.role === 2 && grant.branchId !== null)
  ) ?? []

  if (!isAuthenticated || !user || grants.length === 0) {
    return (
      <section className="page">
        <h2>Access denied</h2>

        <p>
          You do not have an authorized administration grant.
        </p>
      </section>
    )
  }

  const scopeKey = JSON.stringify(
    grants
      .map(g => `${g.organizationId}:${g.branchId}:${g.role}`)
      .sort()
  )

  return (
    <AdminWorkspace
      key={`${user.id}:${scopeKey}`}
      grants={grants}
    />
  )
}

export default AdminPage