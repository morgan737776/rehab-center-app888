import { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Chip,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  Paper,
  Accordion,
  AccordionSummary,
  AccordionDetails,
  Checkbox,
  FormControlLabel,
  Stack,
  Tooltip,
  Alert,
  Divider,
  CircularProgress,
  Card,
  CardContent,
  Menu,
  MenuItem,
  List,
  ListItem,
  ListItemText,
  ListItemIcon,
  Tabs,
  Tab,
  Switch,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { adminService } from '@/services/admin.service'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import SecurityIcon from '@mui/icons-material/Security'
import PeopleIcon from '@mui/icons-material/People'
import InfoIcon from '@mui/icons-material/Info'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import SettingsIcon from '@mui/icons-material/Settings'

interface Role {
  id: string
  name: string
  description?: string
  userCount?: number
  createdAt?: string
}

interface User {
  id: string
  firstName: string
  lastName: string
  email: string
  isActive: boolean
}

const PERMISSIONS = {
  patients: {
    label: 'Пациенты',
    permissions: [
      { name: 'patients.view', label: 'Просмотр пациентов' },
      { name: 'patients.create', label: 'Создание пациентов' },
      { name: 'patients.edit', label: 'Редактирование пациентов' },
      { name: 'patients.delete', label: 'Удаление пациентов' },
      { name: 'patients.diagnoses', label: 'Управление диагнозами' },
      { name: 'patients.courses', label: 'Управление курсами реабилитации' },
    ],
  },
  staff: {
    label: 'Персонал',
    permissions: [
      { name: 'staff.view', label: 'Просмотр персонала' },
      { name: 'staff.create', label: 'Создание сотрудников' },
      { name: 'staff.edit', label: 'Редактирование персонала' },
      { name: 'staff.delete', label: 'Удаление персонала' },
    ],
  },
  appointments: {
    label: 'Назначения',
    permissions: [
      { name: 'appointments.view', label: 'Просмотр назначений' },
      { name: 'appointments.create', label: 'Создание назначений' },
      { name: 'appointments.edit', label: 'Редактирование назначений' },
      { name: 'appointments.delete', label: 'Удаление назначений' },
    ],
  },
  beds: {
    label: 'Стационар',
    permissions: [
      { name: 'beds.view', label: 'Просмотр коек' },
      { name: 'beds.admit', label: 'Размещение пациентов' },
      { name: 'beds.discharge', label: 'Выписка пациентов' },
      { name: 'beds.manage', label: 'Управление коечным фондом' },
    ],
  },
  reports: {
    label: 'Отчеты',
    permissions: [
      { name: 'reports.view', label: 'Просмотр отчетов' },
      { name: 'reports.export', label: 'Экспорт отчетов' },
    ],
  },
  clinical: {
    label: 'Клиническая система (ЕМИАС)',
    permissions: [
      { name: 'clinical.view', label: 'Просмотр клинических документов' },
      { name: 'clinical.create', label: 'Создание клинических документов' },
      { name: 'clinical.edit', label: 'Редактирование клинических документов' },
      { name: 'clinical.delete', label: 'Удаление клинических документов' },
      { name: 'clinical.sign', label: 'Подписание клинических документов' },
      { name: 'clinical.encounters', label: 'Управление случаями обслуживания' },
      { name: 'clinical.orders', label: 'Управление клиническими назначениями' },
      { name: 'clinical.diagnoses', label: 'Управление диагнозами в ЕМИАС' },
      { name: 'clinical.export', label: 'Экспорт клинических документов' },
    ],
  },
  admin: {
    label: 'Администрирование',
    permissions: [
      { name: 'admin.users', label: 'Управление пользователями' },
      { name: 'admin.roles', label: 'Управление ролями' },
      { name: 'admin.settings', label: 'Настройки системы' },
    ],
  },
}

export const RoleManagementTab = () => {
  const queryClient = useQueryClient()
  const [roleDialogOpen, setRoleDialogOpen] = useState(false)
  const [usersDialogOpen, setUsersDialogOpen] = useState(false)
  const [editRole, setEditRole] = useState<Role | null>(null)
  const [selectedRole, setSelectedRole] = useState<Role | null>(null)
  const [roleName, setRoleName] = useState('')
  const [roleDescription, setRoleDescription] = useState('')
  const [expandedRole, setExpandedRole] = useState<string | false>(false)
  const [menuAnchor, setMenuAnchor] = useState<null | HTMLElement>(null)
  const [permissionsDialogOpen, setPermissionsDialogOpen] = useState(false)
  const [selectedRoleForPermissions, setSelectedRoleForPermissions] = useState<Role | null>(null)
  const [permissionsTab, setPermissionsTab] = useState(0)
  const [selectedPermissions, setSelectedPermissions] = useState<Set<string>>(new Set())

  const { data: roles = [], isLoading, error } = useQuery({
    queryKey: ['admin-roles'],
    queryFn: async () => {
      try {
        return await adminService.getRoles()
      } catch {
        return []
      }
    },
  })

  const { data: roleUsers = [] } = useQuery({
    queryKey: ['admin-role-users', selectedRole?.id],
    queryFn: async () => {
      if (!selectedRole?.id) return []
      try {
        const response = await api.get(`/admin/roles/${selectedRole.id}/users`)
        return response.data?.users || []
      } catch {
        return []
      }
    },
    enabled: !!selectedRole?.id && usersDialogOpen,
  })

  const { data: permissionsData, isLoading: permissionsLoading } = useQuery({
    queryKey: ['admin-role-permissions', selectedRoleForPermissions?.id],
    queryFn: async () => {
      if (!selectedRoleForPermissions?.id) return null
      return await adminService.getRolePermissions(selectedRoleForPermissions.id)
    },
    enabled: !!selectedRoleForPermissions?.id && permissionsDialogOpen,
  })

  const { data: allPermissions } = useQuery({
    queryKey: ['admin-all-permissions'],
    queryFn: async () => {
      return await adminService.getPermissions()
    },
  })

  const createRoleMutation = useMutation({
    mutationFn: async (roleData: { name: string; description?: string }) => {
      const response = await adminService.createRole(roleData)
      return response
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-roles'] })
      setRoleDialogOpen(false)
      setRoleName('')
      setRoleDescription('')
      setEditRole(null)
      alert('Роль успешно создана')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при создании роли'
      alert(message)
      console.error('Create role error:', error)
    },
  })

  const updateRoleMutation = useMutation({
    mutationFn: async ({ roleId, roleData }: { roleId: string; roleData: { name?: string; description?: string } }) => {
      const response = await adminService.updateRole(roleId, roleData)
      return response
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-roles'] })
      setRoleDialogOpen(false)
      setEditRole(null)
      setRoleName('')
      setRoleDescription('')
      alert('Роль успешно обновлена')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при обновлении роли'
      alert(message)
      console.error('Update role error:', error)
    },
  })

  const deleteRoleMutation = useMutation({
    mutationFn: async (roleId: string) => {
      await api.delete(`/admin/roles/${roleId}`)
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-roles'] })
      handleCloseMenu()
    },
  })

  const getPermissionsForRole = (roleName: string): string[] => {
    const permissionsMap: Record<string, string[]> = {
      Admin: ['patients.*', 'staff.*', 'appointments.*', 'beds.*', 'reports.*', 'admin.*'],
      Doctor: [
        'patients.view',
        'patients.edit',
        'patients.diagnoses',
        'patients.courses',
        'appointments.*',
        'reports.view',
      ],
      Nurse: ['patients.view', 'appointments.view', 'appointments.edit', 'beds.view'],
      Therapist: ['patients.view', 'appointments.view', 'appointments.edit', 'patients.courses'],
      Registrar: ['patients.view', 'patients.create', 'appointments.create', 'beds.admit'],
    }
    return permissionsMap[roleName] || []
  }

  const handleOpenMenu = (event: React.MouseEvent<HTMLElement>, role: Role) => {
    setMenuAnchor(event.currentTarget)
    setSelectedRole(role)
  }

  const handleCloseMenu = () => {
    setMenuAnchor(null)
    setSelectedRole(null)
  }

  const handleCreate = () => {
    setEditRole(null)
    setRoleName('')
    setRoleDescription('')
    setRoleDialogOpen(true)
  }

  const handleEdit = (role: Role) => {
    setEditRole(role)
    setRoleName(role.name)
    setRoleDescription(role.description || '')
    setRoleDialogOpen(true)
    handleCloseMenu()
  }

  const handleDelete = () => {
    if (selectedRole && confirm(`Вы уверены, что хотите удалить роль "${selectedRole.name}"?`)) {
      deleteRoleMutation.mutate(selectedRole.id)
    }
  }

  const handleSaveRole = () => {
    if (!roleName.trim()) {
      alert('Название роли обязательно')
      return
    }

    if (editRole) {
      updateRoleMutation.mutate({
        roleId: editRole.id,
        roleData: {
          name: roleName,
          description: roleDescription || undefined,
        },
      })
    } else {
      createRoleMutation.mutate({
        name: roleName,
        description: roleDescription || undefined,
      })
    }
  }

  const handleViewUsers = () => {
    if (selectedRole) {
      setUsersDialogOpen(true)
      handleCloseMenu()
    }
  }

  const handleManagePermissions = () => {
    if (selectedRole) {
      setSelectedRoleForPermissions(selectedRole)
      setPermissionsDialogOpen(true)
      handleCloseMenu()
    }
  }

  const handleTogglePermission = (permissionId: string) => {
    const newSelected = new Set(selectedPermissions)
    if (newSelected.has(permissionId)) {
      newSelected.delete(permissionId)
    } else {
      newSelected.add(permissionId)
    }
    setSelectedPermissions(newSelected)
  }

  const handleSelectAllInCategory = (category: string) => {
    if (!allPermissions?.grouped) return

    const categoryData = allPermissions.grouped.find((g: any) => g.category === category)
    if (!categoryData) return

    const newSelected = new Set(selectedPermissions)
    const allInCategory = categoryData.permissions.map((p: any) => p.id)
    const allSelected = allInCategory.every((id: string) => newSelected.has(id))

    if (allSelected) {
      allInCategory.forEach((id: string) => newSelected.delete(id))
    } else {
      allInCategory.forEach((id: string) => newSelected.add(id))
    }

    setSelectedPermissions(newSelected)
  }

  const assignPermissionsMutation = useMutation({
    mutationFn: async ({ roleId, permissionIds }: { roleId: string; permissionIds: string[] }) => {
      await adminService.assignPermissionsToRole(roleId, permissionIds)
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-role-permissions'] })
      queryClient.invalidateQueries({ queryKey: ['admin-roles'] })
      alert('Разрешения успешно назначены')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при назначении разрешений'
      alert(message)
      console.error('Assign permissions error:', error)
    },
  })

  const removePermissionsMutation = useMutation({
    mutationFn: async ({ roleId, permissionIds }: { roleId: string; permissionIds: string[] }) => {
      await adminService.removePermissionsFromRole(roleId, permissionIds)
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-role-permissions'] })
      queryClient.invalidateQueries({ queryKey: ['admin-roles'] })
      alert('Разрешения успешно удалены')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при удалении разрешений'
      alert(message)
      console.error('Remove permissions error:', error)
    },
  })

  const handleSavePermissions = () => {
    if (!selectedRoleForPermissions) return

    const currentPermissionIds = permissionsData?.permissions.map((p) => p.id) || []
    const newPermissionIds = Array.from(selectedPermissions)

    const toAdd = newPermissionIds.filter((id) => !currentPermissionIds.includes(id))
    const toRemove = currentPermissionIds.filter((id) => !newPermissionIds.includes(id))

    if (toAdd.length > 0) {
      assignPermissionsMutation.mutate({ roleId: selectedRoleForPermissions.id, permissionIds: toAdd })
    }

    if (toRemove.length > 0) {
      removePermissionsMutation.mutate({ roleId: selectedRoleForPermissions.id, permissionIds: toRemove })
    }

    if (toAdd.length === 0 && toRemove.length === 0) {
      setPermissionsDialogOpen(false)
      setSelectedRoleForPermissions(null)
      setSelectedPermissions(new Set())
    }
  }

  // Инициализация выбранных разрешений при открытии диалога
  useEffect(() => {
    if (permissionsDialogOpen && permissionsData) {
      const assignedIds = new Set(permissionsData.permissions.map((p) => p.id))
      setSelectedPermissions(assignedIds)
    }
  }, [permissionsDialogOpen, permissionsData])

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Box>
        <Typography color="error">Ошибка загрузки ролей</Typography>
      </Box>
    )
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h6">Управление ролями и правами</Typography>
        <Button variant="contained" startIcon={<AddIcon />} onClick={handleCreate}>
          Добавить роль
        </Button>
      </Box>

      <Grid container spacing={3}>
        <Grid item xs={12} md={8}>
          <TableContainer component={Paper}>
            <Table>
              <TableHead>
                <TableRow>
                  <TableCell>Роль</TableCell>
                  <TableCell>Описание</TableCell>
                  <TableCell>Пользователей</TableCell>
                  <TableCell>Права доступа</TableCell>
                  <TableCell align="right">Действия</TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {roles.length === 0 ? (
                  <TableRow>
                    <TableCell colSpan={5} align="center">
                      <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                        Роли не найдены
                      </Typography>
                    </TableCell>
                  </TableRow>
                ) : (
                  (roles as Role[]).map((role) => {
                    const permissions = getPermissionsForRole(role.name)
                    return (
                      <TableRow key={role.id || role.name} hover>
                        <TableCell>
                          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                            <SecurityIcon color="primary" fontSize="small" />
                            <Chip label={role.name} color="primary" variant="outlined" size="small" />
                          </Box>
                        </TableCell>
                        <TableCell>
                          <Typography variant="body2">{role.description || '-'}</Typography>
                        </TableCell>
                        <TableCell>
                          <Chip
                            icon={<PeopleIcon />}
                            label={role.userCount || 0}
                            size="small"
                            color={role.userCount && role.userCount > 0 ? 'primary' : 'default'}
                          />
                        </TableCell>
                        <TableCell>
                          <Typography variant="caption" color="text.secondary">
                            {permissions.length} разрешений
                          </Typography>
                        </TableCell>
                        <TableCell align="right">
                          <Stack direction="row" spacing={0.5} justifyContent="flex-end">
                            <Tooltip title="Редактировать">
                              <IconButton size="small" onClick={() => handleEdit(role)}>
                                <EditIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            <IconButton size="small" onClick={(e) => handleOpenMenu(e, role)}>
                              <MoreVertIcon fontSize="small" />
                            </IconButton>
                          </Stack>
                        </TableCell>
                      </TableRow>
                    )
                  })
                )}
              </TableBody>
            </Table>
          </TableContainer>
        </Grid>

        <Grid item xs={12} md={4}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Информация о правах
              </Typography>
              <Typography variant="body2" color="text.secondary" paragraph>
                Роли определяют права доступа пользователей к различным функциям системы. Настройка детальных разрешений
                будет доступна после реализации системы Permissions.
              </Typography>
              <Box component="ul" sx={{ mt: 2, pl: 2 }}>
                <li>
                  <Typography variant="body2">
                    <strong>Admin</strong> - Полный доступ ко всем функциям
                  </Typography>
                </li>
                <li>
                  <Typography variant="body2">
                    <strong>Doctor</strong> - Управление пациентами, диагнозами, курсами
                  </Typography>
                </li>
                <li>
                  <Typography variant="body2">
                    <strong>Nurse</strong> - Просмотр и заполнение процедур
                  </Typography>
                </li>
                <li>
                  <Typography variant="body2">
                    <strong>Therapist</strong> - Работа с курсами реабилитации
                  </Typography>
                </li>
                <li>
                  <Typography variant="body2">
                    <strong>Registrar</strong> - Регистрация пациентов и назначений
                  </Typography>
                </li>
              </Box>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Role Permissions Details */}
      <Box sx={{ mt: 3 }}>
        <Typography variant="h6" gutterBottom>
          Детализация прав доступа по ролям
        </Typography>
        {roles.map((role: Role) => {
          const permissions = getPermissionsForRole(role.name)
          return (
            <Accordion
              key={role.id || role.name}
              expanded={expandedRole === role.name}
              onChange={(_, isExpanded) => setExpandedRole(isExpanded ? role.name : false)}
              sx={{ mt: 2 }}
            >
              <AccordionSummary expandIcon={<ExpandMoreIcon />}>
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, width: '100%' }}>
                  <SecurityIcon color="primary" />
                  <Typography variant="h6">{role.name}</Typography>
                  <Chip label={`${permissions.length} разрешений`} size="small" sx={{ ml: 'auto' }} />
                </Box>
              </AccordionSummary>
              <AccordionDetails>
                <Typography variant="body2" color="text.secondary" paragraph>
                  {role.description || 'Описание отсутствует'}
                </Typography>
                <Divider sx={{ my: 2 }} />
                <Typography variant="subtitle2" gutterBottom>
                  Права доступа:
                </Typography>
                <Grid container spacing={2}>
                  {Object.entries(PERMISSIONS).map(([category, categoryData]) => (
                    <Grid item xs={12} sm={6} md={4} key={category}>
                      <Paper variant="outlined" sx={{ p: 2 }}>
                        <Typography variant="subtitle2" gutterBottom>
                          {categoryData.label}
                        </Typography>
                        <Stack spacing={0.5}>
                          {categoryData.permissions.map((perm) => {
                            const hasPermission = permissions.some(
                              (p) => p === perm.name || p === `${category}.*` || p === 'admin.*'
                            )
                            return (
                              <FormControlLabel
                                key={perm.name}
                                control={<Checkbox checked={hasPermission} disabled size="small" />}
                                label={perm.label}
                              />
                            )
                          })}
                        </Stack>
                      </Paper>
                    </Grid>
                  ))}
                </Grid>
              </AccordionDetails>
            </Accordion>
          )
        })}
      </Box>

      {/* Action Menu */}
      <Menu anchorEl={menuAnchor} open={Boolean(menuAnchor)} onClose={handleCloseMenu}>
        <MenuItem onClick={handleViewUsers}>
          <PeopleIcon sx={{ mr: 1 }} fontSize="small" />
          Показать пользователей
        </MenuItem>
        <MenuItem onClick={handleManagePermissions}>
          <SettingsIcon sx={{ mr: 1 }} fontSize="small" />
          Управление разрешениями
        </MenuItem>
        <MenuItem onClick={() => selectedRole && handleEdit(selectedRole)}>
          <EditIcon sx={{ mr: 1 }} fontSize="small" />
          Редактировать
        </MenuItem>
        <Divider />
        <MenuItem onClick={handleDelete} sx={{ color: 'error.main' }} disabled={selectedRole?.name === 'Admin'}>
          <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
          Удалить
        </MenuItem>
      </Menu>

      {/* Role Dialog */}
      <Dialog
        open={roleDialogOpen}
        onClose={() => {
          setRoleDialogOpen(false)
          setEditRole(null)
          setRoleName('')
          setRoleDescription('')
        }}
        maxWidth="sm"
        fullWidth
      >
        <DialogTitle>{editRole ? 'Редактирование роли' : 'Добавление роли'}</DialogTitle>
        <DialogContent>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Название роли"
                value={roleName}
                onChange={(e) => setRoleName(e.target.value)}
                size="small"
                required
                disabled={!!editRole && editRole.name === 'Admin'}
                helperText={editRole && editRole.name === 'Admin' ? 'Название системной роли нельзя изменить' : ''}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Описание"
                multiline
                rows={3}
                value={roleDescription}
                onChange={(e) => setRoleDescription(e.target.value)}
                size="small"
                placeholder="Опишите назначение и права этой роли..."
              />
            </Grid>
            <Grid item xs={12}>
              <Alert severity="info" icon={<InfoIcon />}>
                Настройка детальных разрешений будет доступна после реализации системы Permissions
              </Alert>
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => {
              setRoleDialogOpen(false)
              setEditRole(null)
              setRoleName('')
              setRoleDescription('')
            }}
          >
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleSaveRole}
            disabled={createRoleMutation.isPending || updateRoleMutation.isPending || !roleName.trim()}
          >
            {createRoleMutation.isPending || updateRoleMutation.isPending ? (
              <CircularProgress size={20} />
            ) : editRole ? (
              'Сохранить'
            ) : (
              'Создать'
            )}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Role Users Dialog */}
      <Dialog open={usersDialogOpen} onClose={() => setUsersDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>
          Пользователи роли: <strong>{selectedRole?.name}</strong>
        </DialogTitle>
        <DialogContent>
          {roleUsers.length === 0 ? (
            <Alert severity="info">В этой роли нет пользователей</Alert>
          ) : (
            <List>
              {(roleUsers as User[]).map((user) => (
                <ListItem key={user.id}>
                  <ListItemIcon>
                    <PeopleIcon />
                  </ListItemIcon>
                  <ListItemText
                    primary={`${user.firstName} ${user.lastName}`}
                    secondary={user.email}
                  />
                  <Chip
                    label={user.isActive ? 'Активен' : 'Неактивен'}
                    size="small"
                    color={user.isActive ? 'success' : 'default'}
                  />
                </ListItem>
              ))}
            </List>
          )}
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setUsersDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>

      {/* Permissions Dialog */}
      <Dialog
        open={permissionsDialogOpen}
        onClose={() => {
          setPermissionsDialogOpen(false)
          setSelectedRoleForPermissions(null)
          setSelectedPermissions(new Set())
        }}
        maxWidth="lg"
        fullWidth
      >
        <DialogTitle>
          Управление разрешениями: {selectedRoleForPermissions?.name}
        </DialogTitle>
        <DialogContent>
          {permissionsLoading ? (
            <LoadingSpinner />
          ) : allPermissions?.grouped ? (
            <Box>
              <Tabs value={permissionsTab} onChange={(_, v) => setPermissionsTab(v)} sx={{ mb: 2 }}>
                <Tab label="По категориям" />
                <Tab label="Все разрешения" />
              </Tabs>

              {permissionsTab === 0 && (
                <Grid container spacing={2}>
                  {allPermissions.grouped.map((category: any) => {
                    const categoryPermissions = category.permissions || []
                    const allSelected = categoryPermissions.every((p: any) =>
                      selectedPermissions.has(p.id)
                    )
                    const someSelected = categoryPermissions.some((p: any) =>
                      selectedPermissions.has(p.id)
                    )

                    return (
                      <Grid item xs={12} md={6} key={category.category}>
                        <Paper variant="outlined" sx={{ p: 2 }}>
                          <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 1 }}>
                            <Typography variant="subtitle1" fontWeight="bold">
                              {category.category === 'patients' && 'Пациенты'}
                              {category.category === 'staff' && 'Персонал'}
                              {category.category === 'appointments' && 'Назначения'}
                              {category.category === 'beds' && 'Стационар'}
                              {category.category === 'reports' && 'Отчеты'}
                              {category.category === 'admin' && 'Администрирование'}
                            </Typography>
                            <FormControlLabel
                              control={
                                <Checkbox
                                  checked={allSelected}
                                  indeterminate={someSelected && !allSelected}
                                  onChange={() => handleSelectAllInCategory(category.category)}
                                />
                              }
                              label="Выбрать все"
                            />
                          </Box>
                          <Stack spacing={0.5}>
                            {categoryPermissions.map((perm: any) => (
                              <FormControlLabel
                                key={perm.id}
                                control={
                                  <Checkbox
                                    checked={selectedPermissions.has(perm.id)}
                                    onChange={() => handleTogglePermission(perm.id)}
                                  />
                                }
                                label={
                                  <Box>
                                    <Typography variant="body2">{perm.displayName}</Typography>
                                    {perm.description && (
                                      <Typography variant="caption" color="text.secondary">
                                        {perm.description}
                                      </Typography>
                                    )}
                                  </Box>
                                }
                              />
                            ))}
                          </Stack>
                        </Paper>
                      </Grid>
                    )
                  })}
                </Grid>
              )}

              {permissionsTab === 1 && (
                <Box>
                  {permissionsData?.allPermissions?.map((perm: any) => (
                    <FormControlLabel
                      key={perm.id}
                      control={
                        <Checkbox
                          checked={selectedPermissions.has(perm.id)}
                          onChange={() => handleTogglePermission(perm.id)}
                        />
                      }
                      label={
                        <Box>
                          <Typography variant="body2">
                            <Chip label={perm.category} size="small" sx={{ mr: 1 }} />
                            {perm.displayName}
                          </Typography>
                          {perm.description && (
                            <Typography variant="caption" color="text.secondary">
                              {perm.description}
                            </Typography>
                          )}
                        </Box>
                      }
                      sx={{ display: 'block', mb: 1 }}
                    />
                  ))}
                </Box>
              )}

              <Typography variant="caption" color="text.secondary" sx={{ mt: 2, display: 'block' }}>
                Выбрано разрешений: {selectedPermissions.size}
              </Typography>
            </Box>
          ) : (
            <Alert severity="info">Загрузка разрешений...</Alert>
          )}
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => {
              setPermissionsDialogOpen(false)
              setSelectedRoleForPermissions(null)
              setSelectedPermissions(new Set())
            }}
          >
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleSavePermissions}
            disabled={
              assignPermissionsMutation.isPending ||
              removePermissionsMutation.isPending ||
              !selectedRoleForPermissions
            }
          >
            {assignPermissionsMutation.isPending || removePermissionsMutation.isPending ? (
              <CircularProgress size={20} />
            ) : (
              'Сохранить разрешения'
            )}
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}
