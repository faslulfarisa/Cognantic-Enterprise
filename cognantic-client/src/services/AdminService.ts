import apiClient from '../lib/api/apiClient'
import type {
  AdminStatsResponse,
  VettingItem,
  VettingActionResponse,
  WithdrawalRequestDto,
  WithdrawalActionResponse,
} from '../types'

// P01 response interfaces

export interface OrganizationResponse {
  id: string
  name: string
  rowVersion: string
}

export interface OrganizationPage {
  items: OrganizationResponse[]
  nextCursor: string | null
}

export interface BranchResponse {
  id: string
  organizationId: string
  name: string
  rowVersion: string
}

export interface BranchPage {
  items: BranchResponse[]
  nextCursor: string | null
}
export interface DepartmentResponse {
  id: string
  organizationId: string
  branchId: string
  name: string
  rowVersion: string
}

export interface DepartmentPage {
  items: DepartmentResponse[]
  nextCursor: string | null
}
export interface ClinicianAssignmentResponse {
  id: string
  organizationId: string
  branchId: string
  clinicianProfileId: string
  effectiveFromUtc: string
  effectiveToUtc: string | null
  isActive: boolean
  rowVersion: string
}

export interface ClinicianAssignmentPage {
  items: ClinicianAssignmentResponse[]
  nextCursor: string | null
}
export interface ClinicServiceResponse {
  id: string
  organizationId: string
  branchId: string
  departmentId: string | null
  name: string
  isPublished: boolean
  rowVersion: string
}

export interface ClinicServicePage {
  items: ClinicServiceResponse[]
  nextCursor: string | null
}
const adminService = {
     // P01 - Organization administration

  getOrganizations: (
    afterId: string | null = null,
    signal?: AbortSignal,
  ): Promise<OrganizationPage> =>
    apiClient.get<OrganizationPage, OrganizationPage>(
      '/organizations',
      {
        params: {
          limit: 50,
          ...(afterId ? { afterId } : {}),
        },
        signal,
      }
    ),

  getOrganization: (
    organizationId: string,
    signal?: AbortSignal,
  ): Promise<OrganizationResponse> =>
    apiClient.get<OrganizationResponse, OrganizationResponse>(
      `/organizations/${organizationId}`,
      { signal }
    ),

  updateOrganization: (
    organizationId: string,
    name: string,
    rowVersion: string,
  ): Promise<OrganizationResponse> =>
    apiClient.put<OrganizationResponse, OrganizationResponse>(
      `/organizations/${organizationId}`,
      { name, rowVersion }
    ),

  // P01 - Branch administration

  getBranches: (
    organizationId: string,
    afterId: string | null = null,
    signal?: AbortSignal,
  ): Promise<BranchPage> =>
    apiClient.get<BranchPage, BranchPage>(
      `/organizations/${organizationId}/branches`,
      {
        params: {
          limit: 50,
          ...(afterId ? { afterId } : {}),
        },
        signal,
      }
    ),

  getBranch: (
    organizationId: string,
    branchId: string,
    signal?: AbortSignal,
  ): Promise<BranchResponse> =>
    apiClient.get<BranchResponse, BranchResponse>(
      `/organizations/${organizationId}/branches/${branchId}`,
      { signal }
    ),

  createBranch: (
    organizationId: string,
    name: string,
  ): Promise<BranchResponse> =>
    apiClient.post<BranchResponse, BranchResponse>(
      `/organizations/${organizationId}/branches`,
      { name }
    ),

  updateBranch: (
    organizationId: string,
    branchId: string,
    name: string,
    rowVersion: string,
  ): Promise<BranchResponse> =>
    apiClient.put<BranchResponse, BranchResponse>(
      `/organizations/${organizationId}/branches/${branchId}`,
      { name, rowVersion }
    ),

  // P01 - Department administration

  getDepartments: (
    organizationId: string,
    branchId: string,
    afterId: string | null = null,
    signal?: AbortSignal,
  ): Promise<DepartmentPage> =>
    apiClient.get<DepartmentPage, DepartmentPage>(
      `/organizations/${organizationId}/branches/${branchId}/departments`,
      {
        params: {
          limit: 50,
          ...(afterId ? { afterId } : {}),
        },
        signal,
      }
    ),

  getDepartment: (
    organizationId: string,
    branchId: string,
    departmentId: string,
    signal?: AbortSignal,
  ): Promise<DepartmentResponse> =>
    apiClient.get<DepartmentResponse, DepartmentResponse>(
      `/organizations/${organizationId}/branches/${branchId}/departments/${departmentId}`,
      { signal }
    ),

  createDepartment: (
    organizationId: string,
    branchId: string,
    name: string,
  ): Promise<DepartmentResponse> =>
    apiClient.post<DepartmentResponse, DepartmentResponse>(
      `/organizations/${organizationId}/branches/${branchId}/departments`,
      { name }
    ),

  updateDepartment: (
    organizationId: string,
    branchId: string,
    departmentId: string,
    name: string,
    rowVersion: string,
  ): Promise<DepartmentResponse> =>
    apiClient.put<DepartmentResponse, DepartmentResponse>(
      `/organizations/${organizationId}/branches/${branchId}/departments/${departmentId}`,
      { name, rowVersion }
    ),
        // P01 - Clinician assignment administration

  getClinicianAssignments: (
    organizationId: string,
    branchId: string,
    afterId: string | null = null,
    signal?: AbortSignal,
  ): Promise<ClinicianAssignmentPage> =>
    apiClient.get<
      ClinicianAssignmentPage,
      ClinicianAssignmentPage
    >(
      `/organizations/${organizationId}/branches/${branchId}/clinician-assignments`,
      {
        params: {
          limit: 50,
          ...(afterId ? { afterId } : {}),
        },
        signal,
      }
    ),

  getClinicianAssignment: (
    organizationId: string,
    branchId: string,
    assignmentId: string,
    signal?: AbortSignal,
  ): Promise<ClinicianAssignmentResponse> =>
    apiClient.get<
      ClinicianAssignmentResponse,
      ClinicianAssignmentResponse
    >(
      `/organizations/${organizationId}/branches/${branchId}/clinician-assignments/${assignmentId}`,
      { signal }
    ),

  createClinicianAssignment: (
    organizationId: string,
    branchId: string,
    clinicianProfileId: string,
  ): Promise<ClinicianAssignmentResponse> =>
    apiClient.post<
      ClinicianAssignmentResponse,
      ClinicianAssignmentResponse
    >(
      `/organizations/${organizationId}/branches/${branchId}/clinician-assignments`,
      { clinicianProfileId }
    ),

  retireClinicianAssignment: (
    organizationId: string,
    branchId: string,
    assignmentId: string,
    rowVersion: string,
  ): Promise<ClinicianAssignmentResponse> =>
    apiClient.post<
      ClinicianAssignmentResponse,
      ClinicianAssignmentResponse
    >(
      `/organizations/${organizationId}/branches/${branchId}/clinician-assignments/${assignmentId}/retire`,
      { rowVersion }
    ),
      // P01 - Clinic service administration

  getClinicServices: (
    organizationId: string,
    branchId: string,
    afterId: string | null = null,
    signal?: AbortSignal,
  ): Promise<ClinicServicePage> =>
    apiClient.get<ClinicServicePage, ClinicServicePage>(
      `/organizations/${organizationId}/branches/${branchId}/services`,
      {
        params: {
          limit: 50,
          ...(afterId ? { afterId } : {}),
        },
        signal,
      }
    ),

  getClinicService: (
    organizationId: string,
    branchId: string,
    serviceId: string,
    signal?: AbortSignal,
  ): Promise<ClinicServiceResponse> =>
    apiClient.get<ClinicServiceResponse, ClinicServiceResponse>(
      `/organizations/${organizationId}/branches/${branchId}/services/${serviceId}`,
      { signal }
    ),

  createClinicService: (
    organizationId: string,
    branchId: string,
    name: string,
    departmentId: string | null,
    isPublished: boolean,
  ): Promise<ClinicServiceResponse> =>
    apiClient.post<ClinicServiceResponse, ClinicServiceResponse>(
      `/organizations/${organizationId}/branches/${branchId}/services`,
      { name, departmentId, isPublished }
    ),

  updateClinicService: (
    organizationId: string,
    branchId: string,
    serviceId: string,
    name: string,
    departmentId: string | null,
    isPublished: boolean,
    rowVersion: string,
  ): Promise<ClinicServiceResponse> =>
    apiClient.put<ClinicServiceResponse, ClinicServiceResponse>(
      `/organizations/${organizationId}/branches/${branchId}/services/${serviceId}`,
      { name, departmentId, isPublished, rowVersion }
    ),

  // Existing P00 methods - preserved

  getStats: (): Promise<AdminStatsResponse> =>
    apiClient.get('/Admin/stats'),

  getVettingList: (pendingOnly = true): Promise<VettingItem[]> =>
    apiClient.get('/Admin/vetting-list', {
      params: { pendingOnly },
    }),

  processVettingAction: (
    clinicianId: string,
    approve: boolean,
    remarks?: string,
  ): Promise<VettingActionResponse> =>
    apiClient.post('/Admin/vetting-action', {
      clinicianId,
      approve,
      remarks,
    }),

  // Withdrawal request management

  getWithdrawalRequests: (
    pendingOnly = true
  ): Promise<WithdrawalRequestDto[]> =>
    apiClient.get('/Admin/withdrawal-requests', {
      params: { pendingOnly },
    }),

  processWithdrawalAction: (
    withdrawalId: string,
    approve: boolean,
    adminNotes?: string,
  ): Promise<WithdrawalActionResponse> =>
    apiClient.post('/Admin/withdrawal-action', {
      withdrawalId,
      approve,
      adminNotes,
    }),
}

export default adminService