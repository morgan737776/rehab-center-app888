import { useState } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  TextField,
  Button,
  Alert,
  Stack,
  Divider,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  CircularProgress,
  Switch,
  FormControlLabel,
  Paper,
  alpha,
  useTheme,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { mfaService } from '@/services/mfa.service'
import { api } from '@/services/api'
import QrCodeIcon from '@mui/icons-material/QrCode'
import SecurityIcon from '@mui/icons-material/Security'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CancelIcon from '@mui/icons-material/Cancel'

export const MfaSettings = () => {
  const theme = useTheme()
  const queryClient = useQueryClient()
  const [qrDialogOpen, setQrDialogOpen] = useState(false)
  const [verifyDialogOpen, setVerifyDialogOpen] = useState(false)
  const [verificationCode, setVerificationCode] = useState('')
  const [error, setError] = useState('')

  const { data: settings, isLoading: settingsLoading } = useQuery({
    queryKey: ['user-settings'],
    queryFn: async () => {
      const response = await api.get('/auth/settings')
      return response.data
    },
  })

  const { data: mfaSetup, isLoading: mfaSetupLoading, refetch: refetchMfaSetup } = useQuery({
    queryKey: ['mfa-setup'],
    queryFn: () => mfaService.setup(),
    enabled: qrDialogOpen,
  })

  const enableMutation = useMutation({
    mutationFn: (code: string) => mfaService.enable(code),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['user-settings'] })
      queryClient.invalidateQueries({ queryKey: ['mfa-setup'] })
      setVerifyDialogOpen(false)
      setQrDialogOpen(false)
      setVerificationCode('')
      setError('')
    },
    onError: (err: any) => {
      setError(err.response?.data?.message || 'Неверный код верификации')
    },
  })

  const disableMutation = useMutation({
    mutationFn: () => mfaService.disable(),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['user-settings'] })
      setError('')
    },
  })

  const isMfaEnabled = settings?.twoFactorAuth || false

  const handleEnableMfa = async () => {
    setQrDialogOpen(true)
    await refetchMfaSetup()
  }

  const handleVerifyCode = () => {
    if (verificationCode.length !== 6) {
      setError('Код должен состоять из 6 цифр')
      return
    }
    setError('')
    enableMutation.mutate(verificationCode)
  }

  const handleDisableMfa = () => {
    if (confirm('Вы уверены, что хотите отключить двухфакторную аутентификацию? Это снизит безопасность вашей учетной записи.')) {
      disableMutation.mutate()
    }
  }

  if (settingsLoading) {
    return <CircularProgress />
  }

  return (
    <Card>
      <CardContent>
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2, mb: 3 }}>
          <SecurityIcon color="primary" />
          <Typography variant="h6">Двухфакторная аутентификация (MFA)</Typography>
        </Box>

        <Alert severity="info" sx={{ mb: 3 }}>
          Двухфакторная аутентификация добавляет дополнительный уровень безопасности к вашей учетной записи.
          После включения вам потребуется вводить код из приложения-аутентификатора при каждом входе.
        </Alert>

        <Paper
          sx={{
            p: 3,
            mb: 3,
            background: alpha(theme.palette.primary.main, 0.05),
            border: `1px solid ${alpha(theme.palette.primary.main, 0.2)}`,
          }}
        >
          <Stack spacing={2}>
            <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <Box>
                <Typography variant="body1" sx={{ fontWeight: 600, mb: 0.5 }}>
                  Статус MFA
                </Typography>
                <Typography variant="body2" color="text.secondary">
                  {isMfaEnabled
                    ? 'Двухфакторная аутентификация включена'
                    : 'Двухфакторная аутентификация отключена'}
                </Typography>
              </Box>
              <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                {isMfaEnabled ? (
                  <CheckCircleIcon color="success" />
                ) : (
                  <CancelIcon color="disabled" />
                )}
                <FormControlLabel
                  control={
                    <Switch
                      checked={isMfaEnabled}
                      onChange={(e) => {
                        if (e.target.checked) {
                          handleEnableMfa()
                        } else {
                          handleDisableMfa()
                        }
                      }}
                      disabled={enableMutation.isPending || disableMutation.isPending}
                    />
                  }
                  label={isMfaEnabled ? 'Включено' : 'Выключено'}
                />
              </Box>
            </Box>

            {isMfaEnabled && (
              <Button
                variant="outlined"
                startIcon={<QrCodeIcon />}
                onClick={handleEnableMfa}
                disabled={enableMutation.isPending || disableMutation.isPending}
              >
                Показать QR-код
              </Button>
            )}
          </Stack>
        </Paper>

        {/* QR Code Dialog */}
        <Dialog open={qrDialogOpen} onClose={() => setQrDialogOpen(false)} maxWidth="sm" fullWidth>
          <DialogTitle>Настройка MFA</DialogTitle>
          <DialogContent>
            {mfaSetupLoading ? (
              <Box sx={{ display: 'flex', justifyContent: 'center', p: 4 }}>
                <CircularProgress />
              </Box>
            ) : mfaSetup ? (
              <Stack spacing={3}>
                <Alert severity="info">
                  Отсканируйте QR-код с помощью приложения-аутентификатора (Google Authenticator, Microsoft
                  Authenticator и т.д.)
                </Alert>
                <Box sx={{ display: 'flex', justifyContent: 'center' }}>
                  <img
                    src={mfaSetup.qrCodeUri}
                    alt="QR Code"
                    style={{ width: '256px', height: '256px' }}
                  />
                </Box>
                <Divider />
                <Box>
                  <Typography variant="body2" color="text.secondary" gutterBottom>
                    Или введите ключ вручную:
                  </Typography>
                  <TextField
                    fullWidth
                    value={mfaSetup.manualEntryKey}
                    InputProps={{
                      readOnly: true,
                    }}
                    sx={{ mt: 1 }}
                  />
                </Box>
                <TextField
                  label="Код верификации (6 цифр)"
                  value={verificationCode}
                  onChange={(e) => {
                    const value = e.target.value.replace(/\D/g, '').slice(0, 6)
                    setVerificationCode(value)
                    setError('')
                  }}
                  error={!!error}
                  helperText={error || 'Введите 6-значный код из приложения-аутентификатора'}
                  fullWidth
                  inputProps={{ maxLength: 6 }}
                />
              </Stack>
            ) : null}
          </DialogContent>
          <DialogActions>
            <Button onClick={() => setQrDialogOpen(false)}>Отмена</Button>
            <Button
              variant="contained"
              onClick={handleVerifyCode}
              disabled={verificationCode.length !== 6 || enableMutation.isPending}
            >
              {enableMutation.isPending ? <CircularProgress size={20} /> : 'Включить MFA'}
            </Button>
          </DialogActions>
        </Dialog>
      </CardContent>
    </Card>
  )
}


