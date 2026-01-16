import { useState } from 'react'
import {
  Box,
  Typography,
  Card,
  CardContent,
  Grid,
  Tabs,
  Tab,
  Paper,
  Stack,
  Chip,
  Alert,
  Button,
  IconButton,
  Tooltip,
  alpha,
  LinearProgress,
} from '@mui/material'
import { useQuery } from '@tanstack/react-query'
import { api } from '@/services/api'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { UserManagementTab } from '@/components/admin/UserManagementTab'
import { RoleManagementTab } from '@/components/admin/RoleManagementTab'
import { SystemSettingsTab } from '@/components/admin/SystemSettingsTab'
import { AuditLogTab } from '@/components/admin/AuditLogTab'
import { DictionariesTab } from '@/components/admin/DictionariesTab'
import { SystemMonitoringTab } from '@/components/admin/SystemMonitoringTab'
import { BackupManagementTab } from '@/components/admin/BackupManagementTab'
import { FeatureFlagsTab } from '@/components/admin/FeatureFlagsTab'
import AdminPanelSettingsIcon from '@mui/icons-material/AdminPanelSettings'
import PeopleIcon from '@mui/icons-material/People'
import SecurityIcon from '@mui/icons-material/Security'
import SettingsIcon from '@mui/icons-material/Settings'
import HistoryIcon from '@mui/icons-material/History'
import BookIcon from '@mui/icons-material/Book'
import MonitoringIcon from '@mui/icons-material/MonitorHeart'
import BackupIcon from '@mui/icons-material/Backup'
import FlagIcon from '@mui/icons-material/Flag'
import RefreshIcon from '@mui/icons-material/Refresh'
import TrendingUpIcon from '@mui/icons-material/TrendingUp'
import TrendingDownIcon from '@mui/icons-material/TrendingDown'
import { useTheme } from '@mui/material/styles'

const AdminPage = () => {
  const theme = useTheme()
  const [activeTab, setActiveTab] = useState(0)

  const { data: systemStats, error: statsError } = useQuery({
    queryKey: ['admin-system-stats'],
    queryFn: async () => {
      try {
        const statsResponse = await api.get('/dashboard/stats')
        return statsResponse.data || {
          totalPatients: 0,
          appointmentsToday: 0,
          totalStaff: 0,
          activeCourses: 0,
          occupiedBeds: 0,
        }
      } catch (error) {
        return {
          totalPatients: 0,
          appointmentsToday: 0,
          totalStaff: 0,
          activeCourses: 0,
          occupiedBeds: 0,
        }
      }
    },
    retry: 1,
  })

  const { data: users = [] } = useQuery({
    queryKey: ['admin-users'],
    queryFn: async () => {
      try {
        const response = await api.get('/admin/users')
        return response.data || []
      } catch {
        return []
      }
    },
    retry: 1,
  })

  const activeUsers = users.filter((u: any) => u.isActive).length
  const inactiveUsers = users.length - activeUsers

  return (
    <Box>
      {/* Header */}
      <Box
        sx={{
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          mb: 4,
          flexWrap: 'wrap',
          gap: 2,
          background: 'linear-gradient(135deg, rgba(37, 99, 235, 0.05) 0%, rgba(124, 58, 237, 0.05) 100%)',
          borderRadius: 3,
          p: 3,
          border: '1px solid',
          borderColor: 'divider',
        }}
      >
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 2 }}>
          <Box
            sx={{
              p: 2,
              borderRadius: 2,
              background: 'linear-gradient(135deg, #2563eb 0%, #7c3aed 100%)',
              color: 'white',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
            }}
          >
            <AdminPanelSettingsIcon sx={{ fontSize: 32 }} />
          </Box>
          <Box>
            <Typography
              variant="h4"
              sx={{
                fontWeight: 700,
                mb: 0.5,
                background: 'linear-gradient(135deg, #2563eb 0%, #7c3aed 100%)',
                backgroundClip: 'text',
                WebkitBackgroundClip: 'text',
                WebkitTextFillColor: 'transparent',
              }}
            >
              Администрирование
            </Typography>
            <Typography variant="body2" color="text.secondary">
              Управление системой и пользователями
            </Typography>
          </Box>
        </Box>
        <Tooltip title="Обновить данные">
          <IconButton
            onClick={() => window.location.reload()}
            sx={{
              border: '1px solid',
              borderColor: 'divider',
              borderRadius: 2,
            }}
          >
            <RefreshIcon />
          </IconButton>
        </Tooltip>
      </Box>

      {/* Statistics */}
      <Grid container spacing={3} sx={{ mb: 4 }}>
        <Grid item xs={12} sm={6} md={3}>
          <Card
            sx={{
              height: '100%',
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              position: 'relative',
              overflow: 'hidden',
              background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.08)} 0%, ${alpha(theme.palette.primary.main, 0.02)} 100%)`,
              border: `1px solid ${alpha(theme.palette.primary.main, 0.15)}`,
              borderRadius: 3,
              boxShadow: `0 2px 12px ${alpha(theme.palette.primary.main, 0.1)}`,
              '&:hover': {
                boxShadow: `0 12px 32px ${alpha(theme.palette.primary.main, 0.25)}`,
                transform: 'translateY(-6px)',
              },
              '&::before': {
                content: '""',
                position: 'absolute',
                top: 0,
                left: 0,
                right: 0,
                height: 4,
                background: `linear-gradient(90deg, ${theme.palette.primary.main}, ${alpha(theme.palette.primary.main, 0.6)})`,
                borderRadius: '3px 3px 0 0',
              },
            }}
          >
            <CardContent sx={{ p: 3 }}>
              <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase', fontSize: '0.75rem' }}>
                  Всего пользователей
                </Typography>
                <PeopleIcon sx={{ color: theme.palette.primary.main, opacity: 0.8 }} />
              </Box>
              <Typography variant="h3" sx={{ color: theme.palette.primary.main, fontWeight: 700, mb: 2 }}>
                {users.length}
              </Typography>
              <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Chip label={`${activeUsers} активных`} size="small" color="success" />
                {inactiveUsers > 0 && <Chip label={`${inactiveUsers} неактивных`} size="small" color="default" />}
              </Box>
              <LinearProgress
                variant="determinate"
                value={(activeUsers / users.length) * 100}
                color="success"
                sx={{ mt: 2, height: 6, borderRadius: 3 }}
              />
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card
            sx={{
              height: '100%',
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              position: 'relative',
              overflow: 'hidden',
              background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.08)} 0%, ${alpha(theme.palette.info.main, 0.02)} 100%)`,
              border: `1px solid ${alpha(theme.palette.info.main, 0.15)}`,
              borderRadius: 3,
              boxShadow: `0 2px 12px ${alpha(theme.palette.info.main, 0.1)}`,
              '&:hover': {
                boxShadow: `0 12px 32px ${alpha(theme.palette.info.main, 0.25)}`,
                transform: 'translateY(-6px)',
              },
              '&::before': {
                content: '""',
                position: 'absolute',
                top: 0,
                left: 0,
                right: 0,
                height: 4,
                background: `linear-gradient(90deg, ${theme.palette.info.main}, ${alpha(theme.palette.info.main, 0.6)})`,
                borderRadius: '3px 3px 0 0',
              },
            }}
          >
            <CardContent sx={{ p: 3 }}>
              <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase', fontSize: '0.75rem' }}>
                  Всего пациентов
                </Typography>
                <PeopleIcon sx={{ color: theme.palette.info.main, opacity: 0.8 }} />
              </Box>
              <Typography variant="h3" sx={{ color: theme.palette.info.main, fontWeight: 700 }}>
                {systemStats?.totalPatients || 0}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card
            sx={{
              height: '100%',
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              position: 'relative',
              overflow: 'hidden',
              background: `linear-gradient(135deg, ${alpha(theme.palette.success.main, 0.08)} 0%, ${alpha(theme.palette.success.main, 0.02)} 100%)`,
              border: `1px solid ${alpha(theme.palette.success.main, 0.15)}`,
              borderRadius: 3,
              boxShadow: `0 2px 12px ${alpha(theme.palette.success.main, 0.1)}`,
              '&:hover': {
                boxShadow: `0 12px 32px ${alpha(theme.palette.success.main, 0.25)}`,
                transform: 'translateY(-6px)',
              },
              '&::before': {
                content: '""',
                position: 'absolute',
                top: 0,
                left: 0,
                right: 0,
                height: 4,
                background: `linear-gradient(90deg, ${theme.palette.success.main}, ${alpha(theme.palette.success.main, 0.6)})`,
                borderRadius: '3px 3px 0 0',
              },
            }}
          >
            <CardContent sx={{ p: 3 }}>
              <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase', fontSize: '0.75rem' }}>
                  Активных курсов
                </Typography>
                <TrendingUpIcon sx={{ color: theme.palette.success.main, opacity: 0.8 }} />
              </Box>
              <Typography variant="h3" sx={{ color: theme.palette.success.main, fontWeight: 700 }}>
                {systemStats?.activeCourses || 0}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
        <Grid item xs={12} sm={6} md={3}>
          <Card
            sx={{
              height: '100%',
              transition: 'all 0.3s cubic-bezier(0.4, 0, 0.2, 1)',
              position: 'relative',
              overflow: 'hidden',
              background: `linear-gradient(135deg, ${alpha(theme.palette.warning.main, 0.08)} 0%, ${alpha(theme.palette.warning.main, 0.02)} 100%)`,
              border: `1px solid ${alpha(theme.palette.warning.main, 0.15)}`,
              borderRadius: 3,
              boxShadow: `0 2px 12px ${alpha(theme.palette.warning.main, 0.1)}`,
              '&:hover': {
                boxShadow: `0 12px 32px ${alpha(theme.palette.warning.main, 0.25)}`,
                transform: 'translateY(-6px)',
              },
              '&::before': {
                content: '""',
                position: 'absolute',
                top: 0,
                left: 0,
                right: 0,
                height: 4,
                background: `linear-gradient(90deg, ${theme.palette.warning.main}, ${alpha(theme.palette.warning.main, 0.6)})`,
                borderRadius: '3px 3px 0 0',
              },
            }}
          >
            <CardContent sx={{ p: 3 }}>
              <Box sx={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', mb: 2 }}>
                <Typography variant="body2" color="text.secondary" sx={{ fontWeight: 600, textTransform: 'uppercase', fontSize: '0.75rem' }}>
                  Занято коек
                </Typography>
                <PeopleIcon sx={{ color: theme.palette.warning.main, opacity: 0.8 }} />
              </Box>
              <Typography variant="h3" sx={{ color: theme.palette.warning.main, fontWeight: 700 }}>
                {systemStats?.occupiedBeds || 0}
              </Typography>
            </CardContent>
          </Card>
        </Grid>
      </Grid>

      {/* Tabs */}
      <Paper
        sx={{
          borderRadius: 3,
          overflow: 'hidden',
          boxShadow: '0 4px 20px rgba(0,0,0,0.08)',
          border: '1px solid',
          borderColor: 'divider',
        }}
      >
        <Box
          sx={{
            borderBottom: 1,
            borderColor: 'divider',
            background: 'linear-gradient(135deg, rgba(37, 99, 235, 0.02) 0%, rgba(124, 58, 237, 0.02) 100%)',
          }}
        >
          <Tabs
            value={activeTab}
            onChange={(_, v) => setActiveTab(v)}
            sx={{
              '& .MuiTab-root': {
                textTransform: 'none',
                fontWeight: 600,
                minHeight: 64,
                '&.Mui-selected': {
                  color: 'primary.main',
                },
              },
              '& .MuiTabs-indicator': {
                height: 3,
                borderRadius: '3px 3px 0 0',
              },
            }}
          >
            <Tab icon={<PeopleIcon />} iconPosition="start" label="Пользователи" />
            <Tab icon={<SecurityIcon />} iconPosition="start" label="Роли и права" />
            <Tab icon={<SettingsIcon />} iconPosition="start" label="Настройки системы" />
            <Tab icon={<HistoryIcon />} iconPosition="start" label="Журнал аудита" />
            <Tab icon={<BookIcon />} iconPosition="start" label="Справочники" />
            <Tab icon={<MonitoringIcon />} iconPosition="start" label="Мониторинг" />
            <Tab icon={<BackupIcon />} iconPosition="start" label="Резервное копирование" />
            <Tab icon={<FlagIcon />} iconPosition="start" label="Feature Flags" />
          </Tabs>
        </Box>

        <Box sx={{ p: 3 }}>
          {activeTab === 0 && <UserManagementTab />}
          {activeTab === 1 && <RoleManagementTab />}
          {activeTab === 2 && <SystemSettingsTab />}
          {activeTab === 3 && <AuditLogTab />}
          {activeTab === 4 && <DictionariesTab />}
          {activeTab === 5 && <SystemMonitoringTab />}
          {activeTab === 6 && <BackupManagementTab />}
          {activeTab === 7 && <FeatureFlagsTab />}
        </Box>
      </Paper>
    </Box>
  )
}

export default AdminPage
