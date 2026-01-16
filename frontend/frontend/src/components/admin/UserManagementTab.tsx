import { useState } from 'react'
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
  TextField,
  InputAdornment,
  Menu,
  MenuItem,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Grid,
  FormControl,
  InputLabel,
  Select,
  Switch,
  FormControlLabel,
  Avatar,
  Stack,
  Tooltip,
  Alert,
  Paper,
  Tabs,
  Tab,
  Divider,
  CircularProgress,
  Input,
  DialogContentText,
  Checkbox,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import PersonAddIcon from '@mui/icons-material/PersonAdd'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import SearchIcon from '@mui/icons-material/Search'
import LockIcon from '@mui/icons-material/Lock'
import LockOpenIcon from '@mui/icons-material/LockOpen'
import BlockIcon from '@mui/icons-material/Block'
import VisibilityIcon from '@mui/icons-material/Visibility'
import VisibilityOffIcon from '@mui/icons-material/VisibilityOff'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import HistoryIcon from '@mui/icons-material/History'
import EmailIcon from '@mui/icons-material/Email'
import PhoneIcon from '@mui/icons-material/Phone'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { UserActivityLog } from './UserActivityLog'

interface User {
  id: string
  firstName: string
  lastName: string
  middleName?: string
  email: string
  phone?: string
  roles: string[]
  isActive: boolean
  isHidden?: boolean
  createdAt: string
  lastLoginAt?: string
  emailConfirmed?: boolean
  lockoutEnabled?: boolean
  lockoutEnd?: string
}

interface Role {
  id: string
  name: string
  description?: string
  userCount?: number
}

export const UserManagementTab = () => {
  const queryClient = useQueryClient()
  const [searchQuery, setSearchQuery] = useState('')
  const [roleFilter, setRoleFilter] = useState<string>('')
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all')
  const [showHidden, setShowHidden] = useState(false)
  const [userDialogOpen, setUserDialogOpen] = useState(false)
  const [passwordDialogOpen, setPasswordDialogOpen] = useState(false)
  const [activityDialogOpen, setActivityDialogOpen] = useState(false)
  const [editUser, setEditUser] = useState<User | null>(null)
  const [menuAnchor, setMenuAnchor] = useState<null | HTMLElement>(null)
  const [selectedUser, setSelectedUser] = useState<User | null>(null)
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [passwordConfirm, setPasswordConfirm] = useState('')
  const [dialogTab, setDialogTab] = useState(0)
  const [selectedUserIds, setSelectedUserIds] = useState<Set<string>>(new Set())
  const [formData, setFormData] = useState({
    firstName: '',
    lastName: '',
    middleName: '',
    email: '',
    isActive: true,
    roles: [] as string[],
  })

  const { data: users = [], isLoading, error } = useQuery({
    queryKey: ['admin-users', showHidden],
    queryFn: async () => {
      try {
        const response = await api.get(`/admin/users${showHidden ? '?includeHidden=true' : ''}`)
        return response.data || []
      } catch (error) {
        console.log('Admin users endpoint not available')
        return []
      }
    },
    retry: 1,
  })

  const { data: roles = [] } = useQuery({
    queryKey: ['admin-roles'],
    queryFn: async () => {
      try {
        const response = await api.get('/admin/roles')
        return response.data || []
      } catch {
        return []
      }
    },
  })

  // Filtered users
  const filteredUsers = users.filter((user: User) => {
    // Фильтруем скрытых пользователей в зависимости от showHidden
    if (!showHidden && user.isHidden) {
      return false
    }
    if (showHidden && !user.isHidden) {
      return false
    }

    const matchesSearch =
      !searchQuery ||
      user.email.toLowerCase().includes(searchQuery.toLowerCase()) ||
      `${user.firstName} ${user.lastName}`.toLowerCase().includes(searchQuery.toLowerCase()) ||
      user.phone?.toLowerCase().includes(searchQuery.toLowerCase())

    const matchesRole = !roleFilter || user.roles.includes(roleFilter)

    const matchesStatus =
      statusFilter === 'all' ||
      (statusFilter === 'active' && user.isActive) ||
      (statusFilter === 'inactive' && !user.isActive)

    return matchesSearch && matchesRole && matchesStatus
  })

  const createUserMutation = useMutation({
    mutationFn: async (userData: any) => {
      const response = await api.post('/admin/users', userData)
      return response.data
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      setUserDialogOpen(false)
      setEditUser(null)
      setPassword('')
      setPasswordConfirm('')
      setFormData({
        firstName: '',
        lastName: '',
        middleName: '',
        email: '',
        isActive: true,
        roles: [],
      })
      alert('Пользователь успешно создан')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при создании пользователя'
      alert(message)
      console.error('Create user error:', error)
    },
  })

  const updateUserMutation = useMutation({
    mutationFn: async ({ userId, userData }: { userId: string; userData: any }) => {
      const response = await api.put(`/admin/users/${userId}`, userData)
      return response.data
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      setUserDialogOpen(false)
      setEditUser(null)
      setFormData({
        firstName: '',
        lastName: '',
        middleName: '',
        email: '',
        isActive: true,
        roles: [],
      })
      alert('Пользователь успешно обновлен')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при обновлении пользователя'
      alert(message)
      console.error('Update user error:', error)
    },
  })

  const toggleUserStatusMutation = useMutation({
    mutationFn: async ({ userId, isActive }: { userId: string; isActive: boolean }) => {
      await api.put(`/admin/users/${userId}/status`, { isActive })
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      handleCloseMenu()
    },
  })

  const changePasswordMutation = useMutation({
    mutationFn: async ({ userId, newPassword }: { userId: string; newPassword: string }) => {
      await api.post(`/admin/users/${userId}/change-password`, { newPassword })
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      setPasswordDialogOpen(false)
      setPassword('')
      setPasswordConfirm('')
      setSelectedUser(null)
      handleCloseMenu()
      alert('Пароль успешно изменен')
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при изменении пароля'
      alert(message)
      console.error('Change password error:', error)
    },
  })

  const deleteUserMutation = useMutation({
    mutationFn: async (userId: string) => {
      const response = await api.delete(`/admin/users/${userId}`)
      return response.data
    },
    onSuccess: (data) => {
      // Инвалидируем все связанные запросы для обновления UI
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      queryClient.invalidateQueries({ queryKey: ['admin-users'], exact: false })
      handleCloseMenu()
      // Показываем сообщение об успехе с деталями
      const message = data?.message || 'Пользователь успешно деактивирован'
      const details = data?.deletedRecordsCount 
        ? ` Помечено как удаленных связанных записей: ${data.deletedRecordsCount}`
        : ''
      alert(message + details)
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при деактивации пользователя'
      alert(message)
      console.error('Delete user error:', error)
    },
  })

  const lockUserMutation = useMutation({
    mutationFn: async ({ userId, lock }: { userId: string; lock: boolean }) => {
      await api.post(`/admin/users/${userId}/lock`, { lock })
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      handleCloseMenu()
    },
  })

  const toggleUserVisibilityMutation = useMutation({
    mutationFn: async ({ userId, isHidden }: { userId: string; isHidden: boolean }) => {
      const response = await api.put(`/admin/users/${userId}/hide`, { isHidden })
      return response.data
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['admin-users'] })
      handleCloseMenu()
    },
    onError: (error: any) => {
      const message = error.response?.data?.message || error.message || 'Ошибка при изменении видимости пользователя'
      alert(message)
      console.error('Toggle user visibility error:', error)
    },
  })

  const handleOpenMenu = (event: React.MouseEvent<HTMLElement>, user: User) => {
    setMenuAnchor(event.currentTarget)
    setSelectedUser(user)
  }

  const handleCloseMenu = () => {
    setMenuAnchor(null)
    setSelectedUser(null)
  }

  const handleEdit = (user: User) => {
    setEditUser(user)
    setDialogTab(0)
    setFormData({
      firstName: user.firstName || '',
      lastName: user.lastName || '',
      middleName: user.middleName || '',
      email: user.email || '',
      isActive: user.isActive,
      roles: user.roles || [],
    })
    setUserDialogOpen(true)
    handleCloseMenu()
  }

  const handleCreate = () => {
    setEditUser(null)
    setDialogTab(0)
    setPassword('')
    setPasswordConfirm('')
    setFormData({
      firstName: '',
      lastName: '',
      middleName: '',
      email: '',
      isActive: true,
      roles: [],
    })
    setUserDialogOpen(true)
  }

  const handleToggleStatus = () => {
    if (selectedUser) {
      toggleUserStatusMutation.mutate({
        userId: selectedUser.id,
        isActive: !selectedUser.isActive,
      })
    }
  }

  const handleResetPassword = () => {
    if (selectedUser) {
      setPassword('')
      setPasswordConfirm('')
      setPasswordDialogOpen(true)
      handleCloseMenu()
    }
  }

  const handleChangePassword = () => {
    if (!selectedUser) return

    if (password.length < 8) {
      alert('Пароль должен содержать минимум 8 символов')
      return
    }

    if (password !== passwordConfirm) {
      alert('Пароли не совпадают')
      return
    }

    changePasswordMutation.mutate({
      userId: selectedUser.id,
      newPassword: password,
    })
  }

  const handleDelete = () => {
    if (selectedUser && confirm(`Вы уверены, что хотите деактивировать пользователя ${selectedUser.email}?\n\nПользователь будет деактивирован (soft delete) и не сможет войти в систему, но все данные будут сохранены для истории и аудита.`)) {
      deleteUserMutation.mutate(selectedUser.id)
    }
  }

  const handleLock = () => {
    if (selectedUser) {
      const lock = !selectedUser.lockoutEnabled
      lockUserMutation.mutate({
        userId: selectedUser.id,
        lock,
      })
    }
  }

  const handleToggleVisibility = () => {
    if (selectedUser) {
      const isHidden = !selectedUser.isHidden
      toggleUserVisibilityMutation.mutate({
        userId: selectedUser.id,
        isHidden,
      })
    }
  }

  const handleSaveUser = () => {
    if (!formData.email || !formData.firstName || !formData.lastName) {
      alert('Заполните все обязательные поля (Имя, Фамилия, Email)')
      return
    }

    const userData: any = {
      firstName: formData.firstName,
      lastName: formData.lastName,
      middleName: formData.middleName || null,
      email: formData.email,
      isActive: formData.isActive,
      roles: formData.roles || [],
    }

    if (editUser) {
      updateUserMutation.mutate({ userId: editUser.id, userData })
    } else {
      if (!password || password.length < 6) {
        alert('Пароль обязателен и должен содержать минимум 6 символов')
        return
      }
      if (password !== passwordConfirm) {
        alert('Пароли не совпадают')
        return
      }
      userData.password = password
      createUserMutation.mutate(userData)
    }
  }

  const allRoles = Array.from(new Set(users.flatMap((u: User) => u.roles)))

  if (isLoading) {
    return <LoadingSpinner />
  }

  if (error) {
    return (
      <Alert severity="error">
        Ошибка загрузки пользователей: {error instanceof Error ? error.message : 'Неизвестная ошибка'}
      </Alert>
    )
  }

  const activeUsersCount = users.filter((u: User) => u.isActive).length
  const inactiveUsersCount = users.length - activeUsersCount

  return (
    <Box>
      <Box
        sx={{
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          mb: 3,
          flexWrap: 'wrap',
          gap: 2,
        }}
      >
        <Box>
          <Typography variant="h5" sx={{ fontWeight: 700, mb: 0.5 }}>
            Управление пользователями
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Всего: {users.length} • Активных: {activeUsersCount} • Неактивных: {inactiveUsersCount}
          </Typography>
        </Box>
        <Stack direction="row" spacing={1}>
          {selectedUserIds.size > 0 && (
            <>
              <Button
                variant="outlined"
                color="success"
                onClick={() => {
                  selectedUserIds.forEach((id) => {
                    const user = users.find((u: User) => u.id === id)
                    if (user && !user.isActive) {
                      toggleUserStatusMutation.mutate({ userId: id, isActive: true })
                    }
                  })
                  setSelectedUserIds(new Set())
                }}
              >
                Активировать ({selectedUserIds.size})
              </Button>
              <Button
                variant="outlined"
                color="error"
                onClick={() => {
                  if (window.confirm(`Деактивировать ${selectedUserIds.size} пользователей?`)) {
                    selectedUserIds.forEach((id) => {
                      const user = users.find((u: User) => u.id === id)
                      if (user && user.isActive) {
                        toggleUserStatusMutation.mutate({ userId: id, isActive: false })
                      }
                    })
                    setSelectedUserIds(new Set())
                  }
                }}
              >
                Деактивировать ({selectedUserIds.size})
              </Button>
            </>
          )}
          <Button variant="contained" startIcon={<PersonAddIcon />} onClick={handleCreate}>
            Добавить пользователя
          </Button>
        </Stack>
      </Box>

      {/* Filters */}
      <Paper
        sx={{
          p: 2,
          mb: 3,
          borderRadius: 2,
          background: 'linear-gradient(135deg, rgba(37, 99, 235, 0.02) 0%, rgba(124, 58, 237, 0.02) 100%)',
          border: '1px solid',
          borderColor: 'divider',
        }}
      >
        <Stack direction="row" spacing={2} flexWrap="wrap" alignItems="center">
          <TextField
            size="small"
            placeholder="Поиск по имени, email, телефону..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            sx={{ flexGrow: 1, minWidth: 300 }}
            InputProps={{
              startAdornment: (
                <InputAdornment position="start">
                  <SearchIcon />
                </InputAdornment>
              ),
            }}
          />
          <FormControl size="small" sx={{ minWidth: 150 }}>
            <InputLabel>Роль</InputLabel>
            <Select value={roleFilter} label="Роль" onChange={(e) => setRoleFilter(e.target.value)}>
              <MenuItem value="">Все</MenuItem>
              {allRoles.map((role) => (
                <MenuItem key={role} value={role}>
                  {role}
                </MenuItem>
              ))}
            </Select>
          </FormControl>
          <FormControlLabel
            control={
              <Switch
                checked={showHidden}
                onChange={(e) => setShowHidden(e.target.checked)}
                size="small"
              />
            }
            label={showHidden ? 'Показать скрытых' : 'Обычные'}
            sx={{ ml: 1 }}
          />
          <FormControl size="small" sx={{ minWidth: 150 }}>
            <InputLabel>Статус</InputLabel>
            <Select value={statusFilter} label="Статус" onChange={(e) => setStatusFilter(e.target.value as any)}>
              <MenuItem value="all">Все</MenuItem>
              <MenuItem value="active">Активные</MenuItem>
              <MenuItem value="inactive">Неактивные</MenuItem>
            </Select>
          </FormControl>

          {selectedUserIds.size > 0 && (
            <Chip
              label={`Выбрано: ${selectedUserIds.size}`}
              onDelete={() => setSelectedUserIds(new Set())}
              color="primary"
              sx={{ fontWeight: 600 }}
            />
          )}
        </Stack>
      </Paper>

      {/* Users Table */}
      <TableContainer
        component={Paper}
        sx={{
          borderRadius: 2,
          boxShadow: '0 4px 20px rgba(0,0,0,0.08)',
          border: '1px solid',
          borderColor: 'divider',
        }}
      >
        <Table>
          <TableHead>
            <TableRow>
              <TableCell padding="checkbox">
                <Checkbox
                  indeterminate={selectedUserIds.size > 0 && selectedUserIds.size < filteredUsers.length}
                  checked={filteredUsers.length > 0 && selectedUserIds.size === filteredUsers.length}
                  onChange={(e) => {
                    if (e.target.checked) {
                      setSelectedUserIds(new Set(filteredUsers.map((u: User) => u.id)))
                    } else {
                      setSelectedUserIds(new Set())
                    }
                  }}
                />
              </TableCell>
              <TableCell>Пользователь</TableCell>
              <TableCell>Email</TableCell>
              <TableCell>Телефон</TableCell>
              <TableCell>Роли</TableCell>
              <TableCell>Статус</TableCell>
              <TableCell>Последний вход</TableCell>
              <TableCell align="right">Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {filteredUsers.length === 0 ? (
              <TableRow>
                <TableCell colSpan={8} align="center">
                  <Typography variant="body2" color="text.secondary" sx={{ py: 3 }}>
                    Пользователи не найдены
                  </Typography>
                </TableCell>
              </TableRow>
            ) : (
              filteredUsers.map((user: User) => (
                <TableRow
                  key={user.id}
                  hover
                  selected={selectedUserIds.has(user.id)}
                  sx={{
                    '&:hover': {
                      bgcolor: 'action.hover',
                    },
                    '&.Mui-selected': {
                      bgcolor: 'primary.light',
                    },
                  }}
                >
                  <TableCell padding="checkbox">
                    <Checkbox
                      checked={selectedUserIds.has(user.id)}
                      onChange={(e) => {
                        const newSet = new Set(selectedUserIds)
                        if (e.target.checked) {
                          newSet.add(user.id)
                        } else {
                          newSet.delete(user.id)
                        }
                        setSelectedUserIds(newSet)
                      }}
                    />
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                      <Avatar sx={{ bgcolor: 'primary.main', width: 32, height: 32 }}>
                        {user.firstName[0]}
                      </Avatar>
                      <Typography variant="body2" fontWeight="medium">
                        {[user.lastName, user.firstName, user.middleName].filter(Boolean).join(' ')}
                      </Typography>
                    </Box>
                  </TableCell>
                  <TableCell>
                    <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                      <EmailIcon fontSize="small" color="action" />
                      {user.email}
                    </Box>
                  </TableCell>
                  <TableCell>
                    {user.phone ? (
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
                        <PhoneIcon fontSize="small" color="action" />
                        {user.phone}
                      </Box>
                    ) : (
                      '-'
                    )}
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={0.5} flexWrap="wrap">
                      {user.roles.map((role) => (
                        <Chip key={role} label={role} size="small" color="primary" variant="outlined" />
                      ))}
                    </Stack>
                  </TableCell>
                  <TableCell>
                    <Stack direction="row" spacing={1} alignItems="center">
                      <Chip
                        icon={user.isActive ? <CheckCircleIcon /> : <BlockIcon />}
                        label={user.isActive ? 'Активен' : 'Неактивен'}
                        color={user.isActive ? 'success' : 'default'}
                        size="small"
                      />
                      {user.lockoutEnabled && (
                        <Chip label="Заблокирован" size="small" color="error" variant="outlined" />
                      )}
                      {user.isHidden && (
                        <Chip 
                          icon={<VisibilityOffIcon />} 
                          label="Скрыт" 
                          size="small" 
                          color="warning" 
                          variant="outlined" 
                        />
                      )}
                    </Stack>
                  </TableCell>
                  <TableCell>
                    {user.lastLoginAt
                      ? format(parseISO(user.lastLoginAt), 'dd.MM.yyyy HH:mm', { locale: ru })
                      : 'Никогда'}
                  </TableCell>
                  <TableCell align="right">
                    <Stack direction="row" spacing={0.5} justifyContent="flex-end">
                      <Tooltip title="Редактировать">
                        <IconButton size="small" onClick={() => handleEdit(user)}>
                          <EditIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <Tooltip title="Журнал активности">
                        <IconButton
                          size="small"
                          onClick={() => {
                            setSelectedUser(user)
                            setActivityDialogOpen(true)
                          }}
                        >
                          <HistoryIcon fontSize="small" />
                        </IconButton>
                      </Tooltip>
                      <IconButton size="small" onClick={(e) => handleOpenMenu(e, user)}>
                        <MoreVertIcon fontSize="small" />
                      </IconButton>
                    </Stack>
                  </TableCell>
                </TableRow>
              ))
            )}
          </TableBody>
        </Table>
      </TableContainer>

      {/* Action Menu */}
      <Menu anchorEl={menuAnchor} open={Boolean(menuAnchor)} onClose={handleCloseMenu}>
        <MenuItem onClick={handleToggleStatus}>
          {selectedUser?.isActive ? (
            <>
              <BlockIcon sx={{ mr: 1 }} fontSize="small" />
              Деактивировать
            </>
          ) : (
            <>
              <CheckCircleIcon sx={{ mr: 1 }} fontSize="small" />
              Активировать
            </>
          )}
        </MenuItem>
        <MenuItem onClick={handleResetPassword}>
          <LockIcon sx={{ mr: 1 }} fontSize="small" />
          Изменить пароль
        </MenuItem>
        <MenuItem onClick={handleLock}>
          {selectedUser?.lockoutEnabled ? (
            <>
              <LockOpenIcon sx={{ mr: 1 }} fontSize="small" />
              Разблокировать
            </>
          ) : (
            <>
              <LockIcon sx={{ mr: 1 }} fontSize="small" />
              Заблокировать
            </>
          )}
        </MenuItem>
        <MenuItem onClick={handleToggleVisibility}>
          {selectedUser?.isHidden ? (
            <>
              <VisibilityIcon sx={{ mr: 1 }} fontSize="small" />
              Показать пользователя
            </>
          ) : (
            <>
              <VisibilityOffIcon sx={{ mr: 1 }} fontSize="small" />
              Скрыть пользователя
            </>
          )}
        </MenuItem>
        <Divider />
        <MenuItem onClick={() => selectedUser && handleEdit(selectedUser)}>
          <EditIcon sx={{ mr: 1 }} fontSize="small" />
          Редактировать
        </MenuItem>
        <MenuItem onClick={handleDelete} sx={{ color: 'error.main' }}>
          <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
          Деактивировать
        </MenuItem>
      </Menu>

      {/* User Dialog */}
      <Dialog
        open={userDialogOpen}
        onClose={() => {
          setUserDialogOpen(false)
          setEditUser(null)
          setPassword('')
          setPasswordConfirm('')
        }}
        maxWidth="md"
        fullWidth
      >
        <DialogTitle>{editUser ? 'Редактирование пользователя' : 'Добавление пользователя'}</DialogTitle>
        <DialogContent>
          <Tabs value={dialogTab} onChange={(_, v) => setDialogTab(v)} sx={{ mb: 2 }}>
            <Tab label="Основная информация" />
            <Tab label="Роли и права" />
          </Tabs>

          <Box component="form" id="user-form">
            {dialogTab === 0 && (
              <Grid container spacing={2} sx={{ mt: 1 }}>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Имя"
                    name="firstName"
                    value={formData.firstName}
                    onChange={(e) => setFormData({ ...formData, firstName: e.target.value })}
                    size="small"
                    required
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Фамилия"
                    name="lastName"
                    value={formData.lastName}
                    onChange={(e) => setFormData({ ...formData, lastName: e.target.value })}
                    size="small"
                    required
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Отчество"
                    name="middleName"
                    value={formData.middleName}
                    onChange={(e) => setFormData({ ...formData, middleName: e.target.value })}
                    size="small"
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Email"
                    name="email"
                    type="email"
                    value={formData.email}
                    onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                    size="small"
                    required
                    disabled={!!editUser}
                    helperText={editUser ? 'Email нельзя изменить' : ''}
                  />
                </Grid>
                {!editUser && (
                  <>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Пароль"
                        name="password"
                        type={showPassword ? 'text' : 'password'}
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                        size="small"
                        required
                        InputProps={{
                          endAdornment: (
                            <IconButton onClick={() => setShowPassword(!showPassword)} edge="end" size="small">
                              {showPassword ? <VisibilityOffIcon /> : <VisibilityIcon />}
                            </IconButton>
                          ),
                        }}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Подтверждение пароля"
                        type={showPassword ? 'text' : 'password'}
                        value={passwordConfirm}
                        onChange={(e) => setPasswordConfirm(e.target.value)}
                        size="small"
                        required
                        error={password !== passwordConfirm && passwordConfirm.length > 0}
                        helperText={
                          password !== passwordConfirm && passwordConfirm.length > 0
                            ? 'Пароли не совпадают'
                            : 'Минимум 6 символов'
                        }
                      />
                    </Grid>
                  </>
                )}
                <Grid item xs={12}>
                  <FormControlLabel
                    control={
                      <Switch
                        name="isActive"
                        checked={formData.isActive}
                        onChange={(e) => setFormData({ ...formData, isActive: e.target.checked })}
                      />
                    }
                    label="Активен"
                  />
                </Grid>
              </Grid>
            )}

            {dialogTab === 1 && (
              <Grid container spacing={2} sx={{ mt: 1 }}>
                <Grid item xs={12}>
                  <FormControl fullWidth size="small">
                    <InputLabel>Роли</InputLabel>
                    <Select
                      multiple
                      name="roles"
                      value={formData.roles}
                      onChange={(e) => setFormData({ ...formData, roles: e.target.value as string[] })}
                      label="Роли"
                      renderValue={(selected) => (
                        <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.5 }}>
                          {(selected as string[]).map((value) => (
                            <Chip key={value} label={value} size="small" />
                          ))}
                        </Box>
                      )}
                    >
                      {(roles as Role[]).map((role) => (
                        <MenuItem key={role.id || role.name} value={role.name}>
                          <CheckCircleIcon
                            sx={{
                              mr: 1,
                              fontSize: 16,
                              color: formData.roles?.includes(role.name) ? 'primary.main' : 'transparent',
                            }}
                          />
                          {role.name} {role.description && `- ${role.description}`}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
              </Grid>
            )}
          </Box>
        </DialogContent>
        <DialogActions>
          <Button
            onClick={() => {
              setUserDialogOpen(false)
              setEditUser(null)
              setPassword('')
              setPasswordConfirm('')
            }}
          >
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleSaveUser}
            disabled={createUserMutation.isPending || updateUserMutation.isPending}
          >
            {createUserMutation.isPending || updateUserMutation.isPending ? (
              <CircularProgress size={20} />
            ) : editUser ? (
              'Сохранить'
            ) : (
              'Создать'
            )}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Password Dialog */}
      <Dialog open={passwordDialogOpen} onClose={() => setPasswordDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Изменение пароля</DialogTitle>
        <DialogContent>
          <DialogContentText sx={{ mb: 2 }}>
            Новый пароль для пользователя: <strong>{selectedUser?.email}</strong>
          </DialogContentText>
          <Grid container spacing={2}>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Новый пароль"
                type={showPassword ? 'text' : 'password'}
                value={password}
                onChange={(e) => setPassword(e.target.value)}
                size="small"
                required
                InputProps={{
                  endAdornment: (
                    <IconButton onClick={() => setShowPassword(!showPassword)} edge="end" size="small">
                      {showPassword ? <VisibilityOffIcon /> : <VisibilityIcon />}
                    </IconButton>
                  ),
                }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Подтверждение пароля"
                type={showPassword ? 'text' : 'password'}
                value={passwordConfirm}
                onChange={(e) => setPasswordConfirm(e.target.value)}
                size="small"
                required
                error={password !== passwordConfirm && passwordConfirm.length > 0}
                helperText={
                  password !== passwordConfirm && passwordConfirm.length > 0
                    ? 'Пароли не совпадают'
                    : 'Минимум 6 символов'
                }
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setPasswordDialogOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleChangePassword}
            disabled={changePasswordMutation.isPending || password.length < 8 || password !== passwordConfirm}
          >
            {changePasswordMutation.isPending ? <CircularProgress size={20} /> : 'Изменить пароль'}
          </Button>
        </DialogActions>
      </Dialog>

      {/* Activity Dialog */}
      <Dialog open={activityDialogOpen} onClose={() => setActivityDialogOpen(false)} maxWidth="lg" fullWidth>
        <DialogTitle>
          Журнал активности: {selectedUser?.firstName} {selectedUser?.lastName}
        </DialogTitle>
        <DialogContent>
          <UserActivityLog userId={selectedUser?.id || ''} />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setActivityDialogOpen(false)}>Закрыть</Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}
