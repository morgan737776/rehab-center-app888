import { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
} from '@mui/material'
import PhoneIcon from '@mui/icons-material/Phone'
import EventIcon from '@mui/icons-material/Event'
import ListAltIcon from '@mui/icons-material/ListAlt'
import BlockIcon from '@mui/icons-material/Block'
import { CallRecordsTab } from '@/components/socialMonitoring/CallRecordsTab'
import { CommitteeScheduleTab } from '@/components/socialMonitoring/CommitteeScheduleTab'
import { WaitingListTab } from '@/components/socialMonitoring/WaitingListTab'
import { BlacklistTab } from '@/components/socialMonitoring/BlacklistTab'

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
      id={`social-monitoring-tabpanel-${index}`}
      aria-labelledby={`social-monitoring-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ pt: 3 }}>{children}</Box>}
    </div>
  )
}

const SocialMonitoringPage = () => {
  const [tabValue, setTabValue] = useState(0)

  return (
    <Box sx={{ width: '100%', height: '100%', p: 3 }}>
      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" component="h1" gutterBottom>
          Социальный мониторинг
        </Typography>
        <Typography variant="body1" color="text.secondary">
          Регистрация обращений, запись на комиссии, управление очередями
        </Typography>
      </Box>

      <Paper sx={{ width: '100%' }}>
        <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
          <Tabs
            value={tabValue}
            onChange={(_, v) => setTabValue(v)}
            aria-label="social monitoring tabs"
          >
            <Tab
              icon={<PhoneIcon />}
              iconPosition="start"
              label="Реестр звонков"
              id="social-monitoring-tab-0"
              aria-controls="social-monitoring-tabpanel-0"
            />
            <Tab
              icon={<EventIcon />}
              iconPosition="start"
              label="Расписание комиссий"
              id="social-monitoring-tab-1"
              aria-controls="social-monitoring-tabpanel-1"
            />
            <Tab
              icon={<ListAltIcon />}
              iconPosition="start"
              label="Лист ожидания"
              id="social-monitoring-tab-2"
              aria-controls="social-monitoring-tabpanel-2"
            />
            <Tab
              icon={<BlockIcon />}
              iconPosition="start"
              label="Чёрный список"
              id="social-monitoring-tab-3"
              aria-controls="social-monitoring-tabpanel-3"
            />
          </Tabs>
        </Box>

        <Box sx={{ p: 3 }}>
          <TabPanel value={tabValue} index={0}>
            <CallRecordsTab />
          </TabPanel>
          <TabPanel value={tabValue} index={1}>
            <CommitteeScheduleTab />
          </TabPanel>
          <TabPanel value={tabValue} index={2}>
            <WaitingListTab />
          </TabPanel>
          <TabPanel value={tabValue} index={3}>
            <BlacklistTab />
          </TabPanel>
        </Box>
      </Paper>
    </Box>
  )
}

export default SocialMonitoringPage
