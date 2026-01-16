import React, { useState, useEffect } from 'react'
import { Box, Grid, Typography, Tabs, Tab, Alert } from '@mui/material'
import { useAuthStore } from '@/stores/authStore'
import { DraftDocumentsWidget } from '@/components/workplace/DraftDocumentsWidget'
import { NotificationsWidget } from '@/components/workplace/NotificationsWidget'
import { ClinicalAlertsWidget } from '@/components/workplace/ClinicalAlertsWidget'
import { DoctorKPICard } from '@/components/workplace/DoctorKPICard'
import { QuickActionsWidget } from '@/components/workplace/QuickActionsWidget'
import { WeekCalendarWidget } from '@/components/workplace/WeekCalendarWidget'
import { ActivePatientsWidget } from '@/components/workplace/ActivePatientsWidget'
import { RemindersWidget } from '@/components/workplace/RemindersWidget'
import { PeriodStatsWidget } from '@/components/workplace/PeriodStatsWidget'
import { ActivityHistoryWidget } from '@/components/workplace/ActivityHistoryWidget'
import { TemplatesWidget } from '@/components/workplace/TemplatesWidget'
import { TeamWidget } from '@/components/workplace/TeamWidget'
import { AnalyticsWidget } from '@/components/workplace/AnalyticsWidget'
import DashboardIcon from '@mui/icons-material/Dashboard'
import WorkIcon from '@mui/icons-material/Work'
import AnalyticsIcon from '@mui/icons-material/Analytics'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div
      role="tabpanel"
      hidden={value !== index}
      id={`workplace-tabpanel-${index}`}
      aria-labelledby={`workplace-tab-${index}`}
      {...other}
    >
      {value === index && (
        <Box sx={{ 
          pt: 1.5, 
          px: { xs: 1.5, sm: 2, md: 3 },
          pb: 2,
          maxWidth: '100%',
        }}>
          {children}
        </Box>
      )}
    </div>
  )
}

const MyWorkplacePage = () => {
  const [activeTab, setActiveTab] = useState(0)
  const user = useAuthStore((state) => state.user)

  // Проверяем, является ли пользователь администратором
  const isAdminUser = user?.roles?.some(role => 
    role.toLowerCase() === 'admin' || role.toLowerCase() === 'administrator'
  ) || false

  // Отладочная информация
  useEffect(() => {
    console.log('MyWorkplacePage - user:', user)
    console.log('MyWorkplacePage - user?.staffId:', user?.staffId, typeof user?.staffId)
    console.log('MyWorkplacePage - user?.roles:', user?.roles)
    console.log('MyWorkplacePage - isAdminUser:', isAdminUser)
    if (!user?.staffId && !isAdminUser) {
      console.warn('⚠️ MyWorkplacePage - user?.staffId is missing! User needs to re-login.')
    }
    if (isAdminUser) {
      console.log('✅ MyWorkplacePage - Admin user detected, widgets should show all data')
    }
  }, [user, isAdminUser])

  const handleTabChange = (_event: React.SyntheticEvent, newValue: number) => {
    setActiveTab(newValue)
  }

  return (
    <Box
      sx={{
        width: '100%',
        height: '100%',
        display: 'flex',
        flexDirection: 'column',
        overflow: 'auto',
        bgcolor: 'background.default',
      }}
    >
      {/* Закрепленный заголовок и вкладки */}
      <Box sx={{ 
        bgcolor: 'background.paper',
        position: 'sticky',
        top: 0,
        zIndex: 10,
        borderBottom: 1,
        borderColor: 'divider',
      }}>
        {/* Заголовок */}
        <Box sx={{ 
          px: { xs: 1.5, sm: 2, md: 3 }, 
          pt: 1.5, 
          pb: 1,
        }}>
          <Typography 
            variant="h6" 
            component="h1" 
            sx={{ 
              fontWeight: 600,
              mb: 0,
              fontSize: '1.1rem',
            }}
          >
            Мой кабинет
          </Typography>
        </Box>
        
        {/* Вкладки */}
        <Box sx={{ 
          borderTop: 1, 
          borderColor: 'divider',
        }}>
          <Tabs
            value={activeTab}
            onChange={handleTabChange}
            variant="scrollable"
            scrollButtons="auto"
            sx={{ 
              minHeight: 40,
              '& .MuiTab-root': {
                minHeight: 40,
                py: 0.5,
                px: 1.5,
                textTransform: 'none',
                fontSize: '0.8125rem',
                fontWeight: 500,
              }
            }}
          >
            <Tab
              icon={<DashboardIcon sx={{ fontSize: 18 }} />}
              iconPosition="start"
              label="Обзор"
              id="workplace-tab-0"
              aria-controls="workplace-tabpanel-0"
            />
            <Tab
              icon={<WorkIcon sx={{ fontSize: 18 }} />}
              iconPosition="start"
              label="Работа"
              id="workplace-tab-1"
              aria-controls="workplace-tabpanel-1"
            />
            <Tab
              icon={<AnalyticsIcon sx={{ fontSize: 18 }} />}
              iconPosition="start"
              label="Аналитика"
              id="workplace-tab-2"
              aria-controls="workplace-tabpanel-2"
            />
          </Tabs>
        </Box>
      </Box>

      <Box sx={{ flex: 1, overflow: 'auto', width: '100%' }}>
      {/* Вкладка: Обзор */}
      <TabPanel value={activeTab} index={0}>
        {isAdminUser && (
          <Alert 
            severity="info" 
            sx={{ mb: 1.5, py: 1 }}
            icon={<DashboardIcon sx={{ fontSize: 18 }} />}
          >
            <Typography variant="body2" fontWeight={600} gutterBottom>
              Вы вошли как системный администратор
            </Typography>
            <Typography variant="caption">
              На этой странице отображается общая статистика системы. Если виджеты пустые, это означает, что в системе пока нет данных (приемов, документов, пациентов и т.д.). 
              Для начала работы создайте сотрудников, пациентов и назначьте приемы через соответствующие разделы системы.
            </Typography>
          </Alert>
        )}
        <Grid container spacing={1}>
          {/* Первая строка: KPI и Быстрые действия */}
          <Grid item xs={12} sm={6} md={4} lg={3}>
            <DoctorKPICard />
          </Grid>
          <Grid item xs={12} sm={6} md={8} lg={9}>
            <QuickActionsWidget />
          </Grid>

          {/* Вторая строка: Календарь и Клинические предупреждения */}
          <Grid item xs={12} lg={6}>
            <WeekCalendarWidget />
          </Grid>
          <Grid item xs={12} lg={6}>
            <ClinicalAlertsWidget />
          </Grid>

          {/* Третья строка: Незавершенные дела и Активные пациенты */}
          <Grid item xs={12} lg={6}>
            <DraftDocumentsWidget />
          </Grid>
          <Grid item xs={12} lg={6}>
            <ActivePatientsWidget />
          </Grid>

          {/* Четвертая строка: Напоминания */}
          <Grid item xs={12} lg={6}>
            <RemindersWidget />
          </Grid>

          {/* Пятая строка: Уведомления */}
          <Grid item xs={12}>
            <NotificationsWidget />
          </Grid>
        </Grid>
      </TabPanel>

      {/* Вкладка: Работа */}
      <TabPanel value={activeTab} index={1}>
        <Grid container spacing={1}>
          {/* Первая строка: Незавершенные дела и Активные пациенты */}
          <Grid item xs={12} lg={6}>
            <DraftDocumentsWidget />
          </Grid>
          <Grid item xs={12} lg={6}>
            <ActivePatientsWidget />
          </Grid>

          {/* Вторая строка: Напоминания */}
          <Grid item xs={12} lg={6}>
            <RemindersWidget />
          </Grid>

          {/* Третья строка: Шаблоны и Команда */}
          <Grid item xs={12} lg={6}>
            <TemplatesWidget />
          </Grid>
          <Grid item xs={12} lg={6}>
            <TeamWidget />
          </Grid>

          {/* Четвертая строка: История активности */}
          <Grid item xs={12}>
            <ActivityHistoryWidget />
          </Grid>
        </Grid>
      </TabPanel>

      {/* Вкладка: Аналитика */}
      <TabPanel value={activeTab} index={2}>
        <Grid container spacing={1}>
          {/* Первая строка: Статистика за период */}
          <Grid item xs={12}>
            <PeriodStatsWidget />
          </Grid>

          {/* Вторая строка: Аналитика и тренды */}
          <Grid item xs={12}>
            <AnalyticsWidget />
          </Grid>
        </Grid>
      </TabPanel>
      </Box>
    </Box>
  )
}

export default MyWorkplacePage

