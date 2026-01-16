import { useState, useEffect } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  Grid,
  TextField,
  Button,
  Avatar,
  Alert,
  Chip,
  Paper,
  Stack,
  List,
  ListItem,
  ListItemIcon,
  ListItemText,
  Divider,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  LinearProgress,
} from '@mui/material'
import { useAuthStore } from '@/stores/authStore'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import AccountCircleIcon from '@mui/icons-material/AccountCircle'
import EditIcon from '@mui/icons-material/Edit'
import EmailIcon from '@mui/icons-material/Email'
import PhoneIcon from '@mui/icons-material/Phone'
import CalendarTodayIcon from '@mui/icons-material/CalendarToday'
import SecurityIcon from '@mui/icons-material/Security'
import VisibilityIcon from '@mui/icons-material/Visibility'
import VisibilityOffIcon from '@mui/icons-material/VisibilityOff'
import PhotoCameraIcon from '@mui/icons-material/PhotoCamera'
import AccessTimeIcon from '@mui/icons-material/AccessTime'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import WarningIcon from '@mui/icons-material/Warning'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import { TextMacroEditor } from '@/components/common/TextMacroEditor'
import AutoFixHighIcon from '@mui/icons-material/AutoFixHigh'

const ProfilePage = () => {
  const { user } = useAuthStore()
  const queryClient = useQueryClient()
  const [editMode, setEditMode] = useState(false)
  const [passwordDialogOpen, setPasswordDialogOpen] = useState(false)
  const [showCurrentPassword, setShowCurrentPassword] = useState(false)
  const [showNewPassword, setShowNewPassword] = useState(false)
  const [showConfirmPassword, setShowConfirmPassword] = useState(false)
  const [avatarPreview, setAvatarPreview] = useState<string | null>(null)
  const [macroEditorOpen, setMacroEditorOpen] = useState(false)

  const [formData, setFormData] = useState({
    firstName: user?.firstName || '',
    lastName: user?.lastName || '',
    middleName: user?.middleName || '',
    email: user?.email || '',
    phone: '',
  })

  const [passwordData, setPasswordData] = useState({
    currentPassword: '',
    newPassword: '',
    confirmPassword: '',
  })

  const { data: profileData, isLoading } = useQuery({
    queryKey: ['user-profile'],
    queryFn: async () => {
      try {
        const response = await api.get('/auth/profile')
        return response.data
      } catch (error) {
        console.error('Error loading profile:', error)
        return {
          firstName: user?.firstName || '',
          lastName: user?.lastName || '',
          middleName: user?.middleName || '',
          email: user?.email || '',
          phone: '',
          createdAt: null,
          lastLoginAt: null,
        }
      }
    },
    enabled: !!user,
  })

  // Статистика пользователя из API
  const { data: userStats } = useQuery({
    queryKey: ['user-stats'],
    queryFn: async () => {
      try {
        const response = await api.get('/auth/stats')
        return response.data
      } catch (error: any) {
        // Если endpoint не найден (404), возвращаем null без ошибки
        if (error.response?.status === 404) {
          console.warn('User stats endpoint not available')
          return null
        }
        console.error('Error loading user stats:', error)
        return null
      }
    },
    enabled: !!user,
  })

  const uploadAvatarMutation = useMutation({
    mutationFn: async (file: File) => {
      const formData = new FormData()
      formData.append('avatar', file)
      const response = await api.post('/auth/avatar', formData, {
        headers: {
          'Content-Type': 'multipart/form-data',
        },
      })
      return response.data
    },
    onSuccess: (data) => {
      if (data.avatarUrl) {
        setAvatarPreview(data.avatarUrl)
      }
      queryClient.invalidateQueries({ queryKey: ['user-profile'] })
      alert('Аватар успешно загружен')
    },
    onError: () => {
      alert('Ошибка загрузки аватара')
    },
  })

  useEffect(() => {
    if (profileData) {
      setFormData({
        firstName: profileData.firstName || user?.firstName || '',
        lastName: profileData.lastName || user?.lastName || '',
        middleName: profileData.middleName || user?.middleName || '',
        email: profileData.email || user?.email || '',
        phone: profileData.phone || '',
      })
    }
  }, [profileData, user])

  const updateProfileMutation = useMutation({
    mutationFn: async (data: typeof formData) => {
      const response = await api.put('/auth/profile', data)
      return response.data
    },
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['user-profile'] })
      setEditMode(false)
      alert('Профиль успешно обновлен')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка обновления профиля')
    },
  })

  const changePasswordMutation = useMutation({
    mutationFn: async (data: { currentPassword: string; newPassword: string }) => {
      const response = await api.post('/auth/change-password', data)
      return response.data
    },
    onSuccess: () => {
      setPasswordData({ currentPassword: '', newPassword: '', confirmPassword: '' })
      setPasswordDialogOpen(false)
      alert('Пароль успешно изменен')
    },
    onError: (error: any) => {
      alert(error.response?.data?.message || 'Ошибка смены пароля')
    },
  })

  const handleSave = () => {
    updateProfileMutation.mutate(formData)
  }

  const handleChangePassword = () => {
    if (passwordData.newPassword !== passwordData.confirmPassword) {
      alert('Пароли не совпадают')
      return
    }
    if (passwordData.newPassword.length < 8) {
      alert('Пароль должен содержать минимум 8 символов')
      return
    }
    changePasswordMutation.mutate({
      currentPassword: passwordData.currentPassword,
      newPassword: passwordData.newPassword,
    })
  }

  const handleAvatarChange = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    if (file) {
      // Валидация размера файла (максимум 2MB)
      if (file.size > 2 * 1024 * 1024) {
        alert('Размер файла не должен превышать 2MB')
        return
      }

      // Валидация типа файла
      if (!file.type.startsWith('image/')) {
        alert('Пожалуйста, выберите изображение')
        return
      }

      // Показываем preview сразу
      const reader = new FileReader()
      reader.onloadend = () => {
        setAvatarPreview(reader.result as string)
      }
      reader.readAsDataURL(file)

      // Загружаем на сервер
      try {
        await uploadAvatarMutation.mutateAsync(file)
      } catch (error) {
        // Если загрузка не удалась, оставляем preview, но показываем ошибку
        console.error('Avatar upload error:', error)
      }
    }
  }

  const getPasswordStrength = (password: string) => {
    if (!password) return { strength: 0, label: '', color: 'default' as const }
    
    let strength = 0
    if (password.length >= 8) strength++
    if (password.length >= 12) strength++
    if (/[a-z]/.test(password) && /[A-Z]/.test(password)) strength++
    if (/\d/.test(password)) strength++
    if (/[!@#$%^&*(),.?":{}|<>]/.test(password)) strength++

    const labels = ['Очень слабый', 'Слабый', 'Средний', 'Хороший', 'Отличный']
    const colors: ('error' | 'warning' | 'info' | 'success')[] = ['error', 'warning', 'warning', 'info', 'success']
    
    return {
      strength: Math.min(strength, 5),
      label: labels[Math.min(strength - 1, 4)] || '',
      color: colors[Math.min(strength - 1, 4)] || 'default',
    }
  }

  if (isLoading) {
    return <LoadingSpinner />
  }

  const displayUser = profileData || user
  const passwordStrength = getPasswordStrength(passwordData.newPassword)

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Мой профиль</Typography>
        <Stack direction="row" spacing={1}>
          {!editMode && (
            <>
              <Button variant="outlined" startIcon={<EditIcon />} onClick={() => setEditMode(true)}>
                Редактировать
              </Button>
              <Button
                variant="outlined"
                startIcon={<SecurityIcon />}
                onClick={() => setPasswordDialogOpen(true)}
              >
                Сменить пароль
              </Button>
            </>
          )}
        </Stack>
      </Box>

      <Grid container spacing={3}>
        {/* Profile Card */}
        <Grid item xs={12} md={4}>
          <Card>
            <CardContent sx={{ textAlign: 'center', position: 'relative' }}>
              <Box sx={{ position: 'relative', display: 'inline-block' }}>
                <Avatar
                  src={avatarPreview || undefined}
                  sx={{
                    width: 150,
                    height: 150,
                    mx: 'auto',
                    mb: 2,
                    bgcolor: 'primary.main',
                    fontSize: '3.5rem',
                    border: '4px solid',
                    borderColor: 'primary.light',
                  }}
                >
                  {displayUser?.firstName?.[0]}
                  {displayUser?.lastName?.[0]}
                </Avatar>
                <IconButton
                  sx={{
                    position: 'absolute',
                    bottom: 10,
                    right: 'calc(50% - 75px)',
                    bgcolor: 'background.paper',
                    border: '2px solid',
                    borderColor: 'divider',
                    '&:hover': { bgcolor: 'action.hover' },
                  }}
                  component="label"
                >
                  <input type="file" accept="image/*" hidden onChange={handleAvatarChange} />
                  <PhotoCameraIcon />
                </IconButton>
              </Box>
              <Typography variant="h5" gutterBottom fontWeight="bold">
                {displayUser?.firstName} {displayUser?.lastName}
              </Typography>
              {displayUser?.middleName && (
                <Typography variant="body1" color="text.secondary" gutterBottom>
                  {displayUser.middleName}
                </Typography>
              )}
              <Stack direction="row" spacing={0.5} justifyContent="center" sx={{ mt: 1, mb: 2 }}>
                <EmailIcon fontSize="small" color="action" />
                <Typography variant="body2" color="text.secondary">
                  {displayUser?.email}
                </Typography>
              </Stack>
              {displayUser?.phone && (
                <Stack direction="row" spacing={0.5} justifyContent="center" sx={{ mb: 2 }}>
                  <PhoneIcon fontSize="small" color="action" />
                  <Typography variant="body2" color="text.secondary">
                    {displayUser.phone}
                  </Typography>
                </Stack>
              )}
              {(displayUser?.roles || user?.roles || []).length > 0 && (
                <Box sx={{ mt: 2, display: 'flex', gap: 1, justifyContent: 'center', flexWrap: 'wrap' }}>
                  {(displayUser?.roles || user?.roles || []).map((role: string) => (
                    <Chip key={role} label={role} size="small" color="primary" variant="outlined" />
                  ))}
                </Box>
              )}
              {profileData?.lastLoginAt && (
                <Box sx={{ mt: 2 }}>
                  <Typography variant="caption" color="text.secondary">
                    Последний вход:{' '}
                    {format(parseISO(profileData.lastLoginAt), 'dd.MM.yyyy HH:mm', { locale: ru })}
                  </Typography>
                </Box>
              )}
            </CardContent>
          </Card>

          {/* Statistics Card */}
          {userStats && (
            <Card sx={{ mt: 3 }}>
              <CardContent>
                <Typography variant="h6" gutterBottom>
                  Статистика активности
                </Typography>
                <List dense>
                  <ListItem>
                    <ListItemIcon>
                      <CalendarTodayIcon color="primary" />
                    </ListItemIcon>
                    <ListItemText
                      primary={`${userStats.completedAppointments}/${userStats.totalAppointments} назначений`}
                      secondary="Завершено/Всего"
                    />
                  </ListItem>
                  <ListItem>
                    <ListItemIcon>
                      <CheckCircleIcon color="success" />
                    </ListItemIcon>
                    <ListItemText primary={`${userStats.activePatients} пациентов`} secondary="Активные" />
                  </ListItem>
                  <ListItem>
                    <ListItemIcon>
                      <AccessTimeIcon color="info" />
                    </ListItemIcon>
                    <ListItemText primary={`${userStats.totalHours} часов`} secondary="Отработано" />
                  </ListItem>
                </List>
              </CardContent>
            </Card>
          )}
        </Grid>

        {/* Personal Information */}
        <Grid item xs={12} md={8}>
          <Card>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Личная информация
              </Typography>
              <Divider sx={{ mb: 3 }} />

              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Имя"
                    value={formData.firstName}
                    onChange={(e) => setFormData({ ...formData, firstName: e.target.value })}
                    disabled={!editMode}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Фамилия"
                    value={formData.lastName}
                    onChange={(e) => setFormData({ ...formData, lastName: e.target.value })}
                    disabled={!editMode}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Отчество"
                    value={formData.middleName}
                    onChange={(e) => setFormData({ ...formData, middleName: e.target.value })}
                    disabled={!editMode}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Email"
                    type="email"
                    value={formData.email}
                    onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                    disabled={!editMode}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Телефон"
                    value={formData.phone}
                    onChange={(e) => setFormData({ ...formData, phone: e.target.value })}
                    disabled={!editMode}
                  />
                </Grid>
              </Grid>

              {editMode && (
                <Box sx={{ mt: 3, display: 'flex', gap: 2 }}>
                  <Button
                    variant="contained"
                    onClick={handleSave}
                    disabled={updateProfileMutation.isPending}
                  >
                    Сохранить изменения
                  </Button>
                  <Button
                    variant="outlined"
                    onClick={() => {
                      setEditMode(false)
                      if (profileData) {
                        setFormData({
                          firstName: profileData.firstName || user?.firstName || '',
                          lastName: profileData.lastName || user?.lastName || '',
                          middleName: profileData.middleName || user?.middleName || '',
                          email: profileData.email || user?.email || '',
                          phone: profileData.phone || '',
                        })
                      }
                    }}
                  >
                    Отмена
                  </Button>
                </Box>
              )}
            </CardContent>
          </Card>

          {/* Account Information */}
          <Card sx={{ mt: 3 }}>
            <CardContent>
              <Typography variant="h6" gutterBottom>
                Информация об аккаунте
              </Typography>
              <Divider sx={{ mb: 3 }} />
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Дата регистрации
                  </Typography>
                  <Typography variant="body1">
                    {profileData?.createdAt
                      ? format(parseISO(profileData.createdAt), 'dd.MM.yyyy', { locale: ru })
                      : 'Не указано'}
                  </Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Последний вход
                  </Typography>
                  <Typography variant="body1">
                    {profileData?.lastLoginAt
                      ? format(parseISO(profileData.lastLoginAt), 'dd.MM.yyyy HH:mm', { locale: ru })
                      : 'Никогда'}
                  </Typography>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <Typography variant="body2" color="text.secondary">
                    Статус аккаунта
                  </Typography>
                  <Chip
                    icon={profileData?.isActive ? <CheckCircleIcon /> : <WarningIcon />}
                    label={profileData?.isActive ? 'Активен' : 'Неактивен'}
                    color={profileData?.isActive ? 'success' : 'default'}
                    size="small"
                  />
                </Grid>
              </Grid>
            </CardContent>
          </Card>

          {/* Text Macros Management */}
          <Card sx={{ mt: 3 }}>
            <CardContent>
              <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
                <Box>
                  <Typography variant="h6" gutterBottom>
                    Текстовые макросы
                  </Typography>
                  <Typography variant="body2" color="text.secondary">
                    Создавайте шорткаты для быстрой вставки текста в клинических документах. Используйте `.` или `/` для автодополнения.
                  </Typography>
                </Box>
              </Box>
              <Divider sx={{ mb: 2 }} />
              <Alert severity="info" sx={{ mb: 2 }}>
                Введите `.` или `/` в поле текста документа, чтобы увидеть список доступных макросов. Нажмите Enter для применения.
              </Alert>
              <Button
                variant="outlined"
                startIcon={<AutoFixHighIcon />}
                onClick={() => setMacroEditorOpen(true)}
                fullWidth
              >
                Управление макросами
              </Button>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Change Password Dialog */}
      <Dialog open={passwordDialogOpen} onClose={() => setPasswordDialogOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Смена пароля</DialogTitle>
        <DialogContent>
          <Alert severity="info" sx={{ mb: 2 }}>
            Пароль должен содержать минимум 6 символов. Рекомендуется использовать комбинацию букв, цифр и специальных символов.
          </Alert>
          <Grid container spacing={2} sx={{ mt: 1 }}>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Текущий пароль"
                type={showCurrentPassword ? 'text' : 'password'}
                value={passwordData.currentPassword}
                onChange={(e) =>
                  setPasswordData({ ...passwordData, currentPassword: e.target.value })
                }
                InputProps={{
                  endAdornment: (
                    <IconButton
                      onClick={() => setShowCurrentPassword(!showCurrentPassword)}
                      edge="end"
                    >
                      {showCurrentPassword ? <VisibilityOffIcon /> : <VisibilityIcon />}
                    </IconButton>
                  ),
                }}
              />
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Новый пароль"
                type={showNewPassword ? 'text' : 'password'}
                value={passwordData.newPassword}
                onChange={(e) => setPasswordData({ ...passwordData, newPassword: e.target.value })}
                InputProps={{
                  endAdornment: (
                    <IconButton onClick={() => setShowNewPassword(!showNewPassword)} edge="end">
                      {showNewPassword ? <VisibilityOffIcon /> : <VisibilityIcon />}
                    </IconButton>
                  ),
                }}
              />
              {passwordData.newPassword && (
                <Box sx={{ mt: 1 }}>
                  <Typography variant="caption" color={passwordStrength.color + '.main'}>
                    Надёжность: {passwordStrength.label}
                  </Typography>
                  <LinearProgress
                    variant="determinate"
                    value={(passwordStrength.strength / 5) * 100}
                    color={passwordStrength.color}
                    sx={{ mt: 0.5, height: 6, borderRadius: 3 }}
                  />
                </Box>
              )}
            </Grid>
            <Grid item xs={12}>
              <TextField
                fullWidth
                label="Подтвердите пароль"
                type={showConfirmPassword ? 'text' : 'password'}
                value={passwordData.confirmPassword}
                onChange={(e) =>
                  setPasswordData({ ...passwordData, confirmPassword: e.target.value })
                }
                error={passwordData.confirmPassword !== '' && passwordData.newPassword !== passwordData.confirmPassword}
                helperText={
                  passwordData.confirmPassword !== '' && passwordData.newPassword !== passwordData.confirmPassword
                    ? 'Пароли не совпадают'
                    : ''
                }
                InputProps={{
                  endAdornment: (
                    <IconButton
                      onClick={() => setShowConfirmPassword(!showConfirmPassword)}
                      edge="end"
                    >
                      {showConfirmPassword ? <VisibilityOffIcon /> : <VisibilityIcon />}
                    </IconButton>
                  ),
                }}
              />
            </Grid>
          </Grid>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setPasswordDialogOpen(false)
            setPasswordData({ currentPassword: '', newPassword: '', confirmPassword: '' })
          }}>
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={handleChangePassword}
            disabled={
              changePasswordMutation.isPending ||
              !passwordData.currentPassword ||
              !passwordData.newPassword ||
              passwordData.newPassword !== passwordData.confirmPassword ||
              passwordData.newPassword.length < 8
            }
          >
            Изменить пароль
          </Button>
        </DialogActions>
      </Dialog>

      {/* Text Macro Editor Dialog */}
      <TextMacroEditor open={macroEditorOpen} onClose={() => setMacroEditorOpen(false)} />
    </Box>
  )
}

export default ProfilePage
