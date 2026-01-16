import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import {
  Box,
  Container,
  TextField,
  Button,
  Typography,
  Paper,
  Alert,
  InputAdornment,
  IconButton,
  CircularProgress,
  Stack,
  Divider,
  useTheme,
  alpha,
} from '@mui/material'
import {
  Email as EmailIcon,
  Lock as LockIcon,
  Visibility,
  VisibilityOff,
  MedicalServices as MedicalIcon,
  Healing as HealingIcon,
  VerifiedUser as VerifiedIcon,
  Phone as PhoneIcon,
  Person as PersonIcon,
  Dashboard as DashboardIcon,
  BugReport as BugReportIcon,
} from '@mui/icons-material'
import { useAuthStore } from '@/stores/authStore'
import { mfaService } from '@/services/mfa.service'
import { Dialog, DialogTitle, DialogContent, DialogActions } from '@mui/material'

const LoginPage = () => {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [isLoading, setIsLoading] = useState(false)
  const [mfaRequired, setMfaRequired] = useState(false)
  const [mfaCode, setMfaCode] = useState('')
  const [isMfaLoading, setIsMfaLoading] = useState(false)
  const navigate = useNavigate()
  const { login, setUser } = useAuthStore()
  const theme = useTheme()

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError('')
    setIsLoading(true)
    
    try {
      await login(email, password)
      // Если логин успешен, но нужно проверить MFA
      // Для простоты, проверяем через профиль пользователя
      try {
        const { api } = await import('@/services/api')
        const profileResponse = await api.get('/auth/profile')
        const settingsResponse = await api.get('/auth/settings').catch(() => null)
        
        if (settingsResponse?.data?.twoFactorAuth) {
          // MFA включен, но мы уже вошли - значит MFA не требуется для этого входа
          // (backend обрабатывает MFA автоматически через Identity)
          navigate('/dashboard')
        } else {
          navigate('/dashboard')
        }
      } catch {
        navigate('/dashboard')
      }
    } catch (err: any) {
      // Проверяем, требуется ли MFA
      if (err.response?.status === 401 && err.response?.data?.requiresMfa) {
        setMfaRequired(true)
      } else {
        setError(err.message || 'Ошибка при входе в систему')
      }
    } finally {
      setIsLoading(false)
    }
  }

  const handleMfaVerify = async () => {
    if (mfaCode.length !== 6) {
      setError('Код должен состоять из 6 цифр')
      return
    }
    
    setError('')
    setIsMfaLoading(true)
    
    try {
      const response = await mfaService.verify(email, password, mfaCode)
      if (response.user) {
        setUser(response.user)
      }
      setMfaRequired(false)
      setMfaCode('')
      navigate('/dashboard')
    } catch (err: any) {
      setError(err.response?.data?.message || 'Неверный код верификации')
    } finally {
      setIsMfaLoading(false)
    }
  }

  return (
    <Box
      sx={{
        minHeight: '100vh',
        display: 'flex',
        background: `linear-gradient(135deg, ${theme.palette.primary.main} 0%, ${theme.palette.secondary.main} 100%)`,
        position: 'relative',
        overflow: 'hidden',
        '&::before': {
          content: '""',
          position: 'absolute',
          width: '100%',
          height: '100%',
          background: `url("data:image/svg+xml,%3Csvg width='60' height='60' viewBox='0 0 60 60' xmlns='http://www.w3.org/2000/svg'%3E%3Cg fill='none' fill-rule='evenodd'%3E%3Cg fill='%23ffffff' fill-opacity='0.05'%3E%3Cpath d='M36 34v-4h-2v4h-4v2h4v4h2v-4h4v-2h-4zm0-30V0h-2v4h-4v2h4v4h2V6h4V4h-4zM6 34v-4H4v4H0v2h4v4h2v-4h4v-2H6zM6 4V0H4v4H0v2h4v4h2V6h4V4H6z'/%3E%3C/g%3E%3C/g%3E%3C/svg%3E")`,
          opacity: 0.3,
        },
      }}
    >
      <Container maxWidth="lg" sx={{ display: 'flex', alignItems: 'center', minHeight: '100vh', py: 4 }}>
        <Box sx={{ width: '100%', display: 'flex', gap: 4, flexWrap: { xs: 'wrap', lg: 'nowrap' } }}>
          {/* Левая часть - Информация и логотип */}
          <Box
            sx={{
              flex: { xs: '1 1 100%', lg: '0 0 45%' },
              display: 'flex',
              flexDirection: 'column',
              justifyContent: 'center',
              alignItems: { xs: 'center', lg: 'flex-start' },
              textAlign: { xs: 'center', lg: 'left' },
              color: 'white',
              zIndex: 1,
            }}
          >
            <Box
              sx={{
                display: 'flex',
                alignItems: 'center',
                gap: 2,
                mb: 4,
                animation: 'fadeInDown 0.6s ease-out',
                '@keyframes fadeInDown': {
                  from: {
                    opacity: 0,
                    transform: 'translateY(-20px)',
                  },
                  to: {
                    opacity: 1,
                    transform: 'translateY(0)',
                  },
                },
              }}
            >
              <Box
                sx={{
                  width: 80,
                  height: 80,
                  borderRadius: 3,
                  background: 'rgba(255, 255, 255, 0.2)',
                  backdropFilter: 'blur(10px)',
                  display: 'flex',
                  alignItems: 'center',
                  justifyContent: 'center',
                  boxShadow: '0 8px 32px rgba(0, 0, 0, 0.1)',
                  transition: 'all 0.3s ease',
                  animation: 'float 3s ease-in-out infinite',
                  '@keyframes float': {
                    '0%, 100%': {
                      transform: 'translateY(0px)',
                    },
                    '50%': {
                      transform: 'translateY(-10px)',
                    },
                  },
                  '&:hover': {
                    transform: 'scale(1.05)',
                    boxShadow: '0 12px 40px rgba(0, 0, 0, 0.2)',
                  },
                }}
              >
                <MedicalIcon sx={{ fontSize: 50, color: 'white' }} />
              </Box>
              <Box>
                <Typography
                  variant="h3"
                  sx={{
                    fontWeight: 700,
                    mb: 0.5,
                    textShadow: '0 2px 10px rgba(0, 0, 0, 0.2)',
                  }}
                >
                  RehabCenter
                </Typography>
                <Typography variant="h6" sx={{ opacity: 0.9, fontWeight: 400 }}>
                  Менеджер
                </Typography>
              </Box>
            </Box>

            <Typography
              variant="h4"
              sx={{
                mb: 3,
                fontWeight: 600,
                animation: 'fadeIn 0.8s ease-out',
                '@keyframes fadeIn': {
                  from: { opacity: 0 },
                  to: { opacity: 1 },
                },
              }}
            >
              Добро пожаловать
            </Typography>

            <Typography
              variant="body1"
              sx={{
                mb: 4,
                fontSize: '1.1rem',
                opacity: 0.9,
                maxWidth: 500,
                lineHeight: 1.8,
                animation: 'fadeIn 1s ease-out',
              }}
            >
              Система управления реабилитационным центром. 
              Комплексное решение для эффективной работы с пациентами, персоналом и ресурсами.
            </Typography>

            <Stack spacing={2.5} sx={{ maxWidth: 500, animation: 'fadeInUp 1.2s ease-out' }}>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                <Box
                  sx={{
                    width: 48,
                    height: 48,
                    borderRadius: '50%',
                    background: 'rgba(255, 255, 255, 0.2)',
                    backdropFilter: 'blur(10px)',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    boxShadow: '0 4px 12px rgba(0, 0, 0, 0.1)',
                    transition: 'all 0.3s ease',
                    '&:hover': {
                      transform: 'scale(1.1)',
                      background: 'rgba(255, 255, 255, 0.3)',
                    },
                  }}
                >
                  <VerifiedIcon sx={{ color: 'white', fontSize: 28 }} />
                </Box>
                <Box>
                  <Typography variant="subtitle1" fontWeight={600}>
                    Безопасный доступ
                  </Typography>
                </Box>
              </Box>

              <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                <Box
                  sx={{
                    width: 48,
                    height: 48,
                    borderRadius: '50%',
                    background: 'rgba(255, 255, 255, 0.2)',
                    backdropFilter: 'blur(10px)',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    boxShadow: '0 4px 12px rgba(0, 0, 0, 0.1)',
                    transition: 'all 0.3s ease',
                    '&:hover': {
                      transform: 'scale(1.1)',
                      background: 'rgba(255, 255, 255, 0.3)',
                    },
                  }}
                >
                  <LockIcon sx={{ color: 'white', fontSize: 28 }} />
                </Box>
                <Box>
                  <Typography variant="subtitle1" fontWeight={600}>
                    Защищённая аутентификация
                  </Typography>
                </Box>
              </Box>

              <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                <Box
                  sx={{
                    width: 48,
                    height: 48,
                    borderRadius: '50%',
                    background: 'rgba(255, 255, 255, 0.2)',
                    backdropFilter: 'blur(10px)',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    boxShadow: '0 4px 12px rgba(0, 0, 0, 0.1)',
                    transition: 'all 0.3s ease',
                    '&:hover': {
                      transform: 'scale(1.1)',
                      background: 'rgba(255, 255, 255, 0.3)',
                    },
                  }}
                >
                  <HealingIcon sx={{ color: 'white', fontSize: 28 }} />
                </Box>
                <Box>
                  <Typography variant="subtitle1" fontWeight={600}>
                    Комплексный подход
                  </Typography>
                </Box>
              </Box>

              <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
                <Box
                  sx={{
                    width: 48,
                    height: 48,
                    borderRadius: '50%',
                    background: 'rgba(255, 255, 255, 0.2)',
                    backdropFilter: 'blur(10px)',
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'center',
                    boxShadow: '0 4px 12px rgba(0, 0, 0, 0.1)',
                    transition: 'all 0.3s ease',
                    '&:hover': {
                      transform: 'scale(1.1)',
                      background: 'rgba(255, 255, 255, 0.3)',
                    },
                  }}
                >
                  <DashboardIcon sx={{ color: 'white', fontSize: 28 }} />
                </Box>
                <Box>
                  <Typography variant="subtitle1" fontWeight={600}>
                    Полный контроль над процессами реабилитации
                  </Typography>
                </Box>
              </Box>
            </Stack>
          </Box>

          {/* Правая часть - Форма входа */}
          <Box
            sx={{
              flex: { xs: '1 1 100%', lg: '0 0 45%' },
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
            }}
          >
            <Paper
              elevation={24}
              sx={{
                p: { xs: 3, sm: 5 },
                width: '100%',
                maxWidth: 480,
                borderRadius: 4,
                background: 'rgba(255, 255, 255, 0.98)',
                backdropFilter: 'blur(10px)',
                boxShadow: '0 20px 60px rgba(0, 0, 0, 0.3)',
                animation: 'slideInRight 0.6s ease-out',
                '@keyframes slideInRight': {
                  from: {
                    opacity: 0,
                    transform: 'translateX(30px)',
                  },
                  to: {
                    opacity: 1,
                    transform: 'translateX(0)',
                  },
                },
              }}
            >
              <Box sx={{ mb: 4, textAlign: 'center' }}>
                <Typography
                  variant="h4"
                  sx={{
                    fontWeight: 700,
                    mb: 1,
                    background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                    backgroundClip: 'text',
                    WebkitBackgroundClip: 'text',
                    WebkitTextFillColor: 'transparent',
                  }}
                >
                  Вход в систему
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  Введите ваши учетные данные для доступа
                </Typography>
              </Box>

              <form onSubmit={handleSubmit}>
                <Stack spacing={3}>
                  <TextField
                    fullWidth
                    label="Email"
                    type="email"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    required
                    autoComplete="email"
                    autoFocus
                    InputProps={{
                      startAdornment: (
                        <InputAdornment position="start">
                          <EmailIcon color="action" />
                        </InputAdornment>
                      ),
                    }}
                    sx={{
                      animation: 'fadeIn 0.8s ease-out',
                      '& .MuiOutlinedInput-root': {
                        borderRadius: 2,
                        transition: 'all 0.3s ease',
                        '&:hover fieldset': {
                          borderColor: theme.palette.primary.main,
                          transform: 'scale(1.01)',
                        },
                        '&.Mui-focused': {
                          transform: 'scale(1.02)',
                        },
                      },
                    }}
                  />

                  <TextField
                    fullWidth
                    label="Пароль"
                    type={showPassword ? 'text' : 'password'}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    required
                    autoComplete="current-password"
                    InputProps={{
                      startAdornment: (
                        <InputAdornment position="start">
                          <LockIcon color="action" />
                        </InputAdornment>
                      ),
                      endAdornment: (
                        <InputAdornment position="end">
                          <IconButton
                            aria-label="toggle password visibility"
                            onClick={() => setShowPassword(!showPassword)}
                            edge="end"
                            size="small"
                          >
                            {showPassword ? <VisibilityOff /> : <Visibility />}
                          </IconButton>
                        </InputAdornment>
                      ),
                    }}
                    sx={{
                      animation: 'fadeIn 1s ease-out',
                      '& .MuiOutlinedInput-root': {
                        borderRadius: 2,
                        transition: 'all 0.3s ease',
                        '&:hover fieldset': {
                          borderColor: theme.palette.primary.main,
                          transform: 'scale(1.01)',
                        },
                        '&.Mui-focused': {
                          transform: 'scale(1.02)',
                        },
                      },
                    }}
                  />

                  {error && (
                    <Alert
                      severity="error"
                      sx={{
                        borderRadius: 2,
                        animation: 'shake 0.5s ease-in-out',
                        '@keyframes shake': {
                          '0%, 100%': { transform: 'translateX(0)' },
                          '25%': { transform: 'translateX(-10px)' },
                          '75%': { transform: 'translateX(10px)' },
                        },
                      }}
                    >
                      {error}
                    </Alert>
                  )}

                  <Button
                    type="submit"
                    fullWidth
                    variant="contained"
                    size="large"
                    disabled={isLoading}
                    sx={{
                      mt: 2,
                      py: 1.5,
                      borderRadius: 2,
                      fontSize: '1rem',
                      fontWeight: 600,
                      textTransform: 'none',
                      background: `linear-gradient(135deg, ${theme.palette.primary.main}, ${theme.palette.secondary.main})`,
                      boxShadow: `0 4px 15px ${alpha(theme.palette.primary.main, 0.4)}`,
                      '&:hover': {
                        background: `linear-gradient(135deg, ${theme.palette.primary.dark}, ${theme.palette.secondary.dark})`,
                        boxShadow: `0 6px 20px ${alpha(theme.palette.primary.main, 0.6)}`,
                        transform: 'translateY(-2px)',
                      },
                      '&:disabled': {
                        background: theme.palette.action.disabledBackground,
                      },
                      transition: 'all 0.3s ease',
                      animation: 'pulse 2s ease-in-out infinite',
                      '@keyframes pulse': {
                        '0%, 100%': {
                          boxShadow: `0 4px 15px ${alpha(theme.palette.primary.main, 0.4)}`,
                        },
                        '50%': {
                          boxShadow: `0 4px 20px ${alpha(theme.palette.primary.main, 0.6)}`,
                        },
                      },
                    }}
                  >
                    {isLoading ? (
                      <CircularProgress size={24} color="inherit" />
                    ) : (
                      'Войти'
                    )}
                  </Button>
                </Stack>
              </form>

              {/* MFA Dialog */}
              <Dialog open={mfaRequired} onClose={() => setMfaRequired(false)} maxWidth="sm" fullWidth>
                <DialogTitle>Введите код двухфакторной аутентификации</DialogTitle>
                <DialogContent>
                  <Stack spacing={2} sx={{ mt: 1 }}>
                    <Alert severity="info">
                      Откройте приложение-аутентификатор (Google Authenticator, Microsoft Authenticator и т.д.) и введите 6-значный код.
                    </Alert>
                    <TextField
                      label="Код верификации"
                      value={mfaCode}
                      onChange={(e) => {
                        const value = e.target.value.replace(/\D/g, '').slice(0, 6)
                        setMfaCode(value)
                        setError('')
                      }}
                      error={!!error}
                      helperText={error || 'Введите 6-значный код из приложения-аутентификатора'}
                      fullWidth
                      autoFocus
                      inputProps={{ maxLength: 6 }}
                      placeholder="000000"
                    />
                  </Stack>
                </DialogContent>
                <DialogActions>
                  <Button onClick={() => {
                    setMfaRequired(false)
                    setMfaCode('')
                    setError('')
                  }}>
                    Отмена
                  </Button>
                  <Button
                    variant="contained"
                    onClick={handleMfaVerify}
                    disabled={mfaCode.length !== 6 || isMfaLoading}
                  >
                    {isMfaLoading ? <CircularProgress size={20} /> : 'Войти'}
                  </Button>
                </DialogActions>
              </Dialog>

              {/* Footer */}
              <Box
                sx={{
                  mt: 4,
                  pt: 3,
                  borderTop: 1,
                  borderColor: 'divider',
                  textAlign: 'center',
                }}
              >
                <Typography
                  variant="body2"
                  sx={{
                    mb: 2,
                    fontWeight: 600,
                    color: theme.palette.primary.main,
                    animation: 'fadeInUp 1.5s ease-out',
                    '@keyframes fadeInUp': {
                      from: {
                        opacity: 0,
                        transform: 'translateY(10px)',
                      },
                      to: {
                        opacity: 1,
                        transform: 'translateY(0)',
                      },
                    },
                  }}
                >
                  Совместная разработка специально для ГБУ ЦРИ „Царицыно"
                </Typography>
                <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mb: 1 }}>
                  © {new Date().getFullYear()} RehabCenter Manager. Все права защищены.
                </Typography>
                <Box
                  sx={{
                    mt: 2,
                    pt: 2,
                    borderTop: 1,
                    borderColor: 'divider',
                    background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(theme.palette.secondary.main, 0.05)} 100%)`,
                    borderRadius: 2,
                    p: 2,
                  }}
                >
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', mb: 1.5 }}>
                    <PersonIcon sx={{ fontSize: 18, mr: 0.5, color: theme.palette.primary.main }} />
                    <Typography variant="caption" color="text.secondary" sx={{ fontWeight: 600 }}>
                      Разработчик
                    </Typography>
                  </Box>
                  <Typography 
                    variant="caption" 
                    color="text.primary" 
                    sx={{ 
                      display: 'block', 
                      mb: 1.5,
                      fontWeight: 600,
                      fontSize: '0.75rem',
                    }}
                  >
                    Aleksandr Zharkov
                  </Typography>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', mb: 1.5 }}>
                    <BugReportIcon sx={{ fontSize: 18, mr: 0.5, color: theme.palette.secondary.main }} />
                    <Typography
                      variant="caption"
                      sx={{
                        color: theme.palette.text.secondary,
                        fontWeight: 600,
                      }}
                    >
                      Тестировщик
                    </Typography>
                  </Box>
                  <Typography 
                    variant="caption" 
                    color="text.primary" 
                    sx={{ 
                      display: 'block', 
                      mb: 1.5,
                      fontWeight: 600,
                      fontSize: '0.75rem',
                    }}
                  >
                    Musin Damir / Minakova Nadezhda
                  </Typography>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center', mb: 0.5 }}>
                    <EmailIcon sx={{ fontSize: 14, mr: 0.5, color: theme.palette.primary.main }} />
                    <Typography
                      variant="caption"
                      component="a"
                      href="mailto:azharkov73@gmail.com"
                      sx={{
                        color: theme.palette.primary.main,
                        textDecoration: 'none',
                        fontWeight: 500,
                        '&:hover': {
                          textDecoration: 'underline',
                        },
                      }}
                    >
                      azharkov73@gmail.com
                    </Typography>
                  </Box>
                  <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                    <PhoneIcon sx={{ fontSize: 14, mr: 0.5, color: theme.palette.primary.main }} />
                    <Typography
                      variant="caption"
                      component="a"
                      href="tel:+79999713031"
                      sx={{
                        color: theme.palette.primary.main,
                        textDecoration: 'none',
                        fontWeight: 500,
                        '&:hover': {
                          textDecoration: 'underline',
                        },
                      }}
                    >
                      +7-999-971-30-31
                    </Typography>
                  </Box>
                </Box>
              </Box>
            </Paper>
          </Box>
        </Box>
      </Container>
    </Box>
  )
}

export default LoginPage
