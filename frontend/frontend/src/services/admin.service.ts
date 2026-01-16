import { api } from './api'

export interface Permission {
  id: string
  name: string
  displayName: string
  description?: string
  category: string
}

export interface RolePermission {
  id: string
  name: string
  displayName: string
  description?: string
  category: string
  assigned: boolean
}

export interface RolePermissionsData {
  roleId: string
  roleName: string
  permissions: Permission[]
  allPermissions: RolePermission[]
}

export const adminService = {
  // Roles
  async getRoles(): Promise<any[]> {
    const response = await api.get('/admin/roles')
    return response.data
  },

  async createRole(roleData: { name: string; description?: string }): Promise<any> {
    const response = await api.post('/admin/roles', roleData)
    return response.data
  },

  async updateRole(roleId: string, roleData: { name?: string; description?: string }): Promise<any> {
    const response = await api.put(`/admin/roles/${roleId}`, roleData)
    return response.data
  },

  async deleteRole(roleId: string): Promise<void> {
    await api.delete(`/admin/roles/${roleId}`)
  },

  // Permissions
  async getPermissions(): Promise<{ permissions: Permission[]; grouped: any[] }> {
    const response = await api.get('/admin/permissions')
    return response.data
  },

  async getRolePermissions(roleId: string): Promise<RolePermissionsData> {
    const response = await api.get(`/admin/roles/${roleId}/permissions`)
    return response.data
  },

  async assignPermissionsToRole(roleId: string, permissionIds: string[]): Promise<void> {
    await api.post(`/admin/roles/${roleId}/permissions`, { permissionIds })
  },

  async removePermissionsFromRole(roleId: string, permissionIds: string[]): Promise<void> {
    await api.delete(`/admin/roles/${roleId}/permissions`, { data: { permissionIds } })
  },
}

