import { useState } from 'react'
import { useParams, useSearchParams } from 'react-router-dom'
import {
  Box,
  Typography,
  Tabs,
  Tab,
  Paper,
  Stack,
} from '@mui/material'
import {
  EncountersList,
  EncounterDetail,
  ClinicalDocumentsList,
  ClinicalDocumentsView,
  ClinicalOrdersList,
  OrderExecutionList,
  PatientContextBar,
} from '@/components/clinical'
import { useAuthStore } from '@/stores/authStore'
import { WardRoundPage } from '@/pages/WardRoundPage'
import MedicalServicesIcon from '@mui/icons-material/MedicalServices'
import ListIcon from '@mui/icons-material/List'
import DescriptionIcon from '@mui/icons-material/Description'
import AssignmentIcon from '@mui/icons-material/Assignment'
import PlaylistAddCheckIcon from '@mui/icons-material/PlaylistAddCheck'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'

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
      id={`clinical-tabpanel-${index}`}
      aria-labelledby={`clinical-tab-${index}`}
      style={{ flexGrow: 1, display: 'flex', flexDirection: 'column', overflow: 'hidden' }}
      {...other}
    >
      {value === index && <Box sx={{ p: { xs: 1, sm: 2, md: 3 }, flexGrow: 1, overflow: 'auto', m: 0, width: '100%', height: '100%' }}>{children}</Box>}
    </div>
  )
}

export default function ClinicalPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const { user } = useAuthStore()
  const { patientId, encounterId } = useParams<{ patientId?: string; encounterId?: string }>()
  
  // Получаем параметры из query string
  const documentIdFromQuery = searchParams.get('documentId')
  const patientIdFromQuery = searchParams.get('patientId')
  
  // Определяем активную вкладку из URL параметра или по умолчанию
  const tabFromUrl = searchParams.get('tab')
  const defaultTab = tabFromUrl ? parseInt(tabFromUrl) : 0
  const [activeTab, setActiveTab] = useState(defaultTab)
  const [selectedEncounterId, setSelectedEncounterId] = useState<string | null>(encounterId || null)
  
  // Определяем patientId для PatientContextBar
  const currentPatientId = patientIdFromQuery || patientId

  const handleTabChange = (_event: React.SyntheticEvent, newValue: number) => {
    setActiveTab(newValue)
    setSearchParams({ tab: newValue.toString() })
  }

  const handleSelectEncounter = (encounterId: string) => {
    setSelectedEncounterId(encounterId)
    setActiveTab(0) // Переключаемся на вкладку "Случаи обслуживания"
  }

  return (
    <Box sx={{ width: '100%', height: '100%', display: 'flex', flexDirection: 'column', m: 0, p: 0, position: 'relative' }}>
      <Stack spacing={0} sx={{ height: '100%', display: 'flex', flexDirection: 'column', m: 0, p: 0 }}>
        {/* Заголовок */}
        <Paper sx={{ p: { xs: 2, sm: 2.5, md: 3 }, borderRadius: 0, m: 0, boxShadow: 1, flexShrink: 0, px: { xs: 2, sm: 3, md: 4 } }}>
          <Stack direction="row" alignItems="center" spacing={2}>
            <MedicalServicesIcon fontSize="large" color="primary" />
            <Box>
              <Typography variant="h4" component="h1">
                Клиника
              </Typography>
              <Typography variant="body2" color="text.secondary">
                Управление случаями обслуживания, документами, назначениями, листом назначений и режимом обхода
              </Typography>
            </Box>
          </Stack>
        </Paper>

        {/* Patient Context Bar (sticky) - показывается только если есть patientId */}
        {currentPatientId && (
          <Box sx={{ px: { xs: 1, sm: 2, md: 3 } }}>
            <PatientContextBar patientId={currentPatientId} />
          </Box>
        )}

        {/* Вкладки */}
        <Paper sx={{ flexGrow: 1, display: 'flex', flexDirection: 'column', borderRadius: 0, overflow: 'hidden', m: 0, boxShadow: 1, minHeight: 0 }}>
          <Tabs
            value={activeTab}
            onChange={handleTabChange}
            aria-label="клинические вкладки"
            variant="scrollable"
            scrollButtons="auto"
          >
            <Tab
              icon={<ListIcon />}
              iconPosition="start"
              label="Случаи обслуживания"
              id="clinical-tab-0"
              aria-controls="clinical-tabpanel-0"
            />
            <Tab
              icon={<DescriptionIcon />}
              iconPosition="start"
              label="Все документы"
              id="clinical-tab-1"
              aria-controls="clinical-tabpanel-1"
            />
            <Tab
              icon={<AssignmentIcon />}
              iconPosition="start"
              label="Лист назначений"
              id="clinical-tab-2"
              aria-controls="clinical-tabpanel-2"
            />
            <Tab
              icon={<LocalHospitalIcon />}
              iconPosition="start"
              label="Режим обхода"
              id="clinical-tab-3"
              aria-controls="clinical-tabpanel-3"
            />
          </Tabs>

          {/* Вкладка: Случаи обслуживания */}
          <TabPanel value={activeTab} index={0}>
            {selectedEncounterId ? (
              <EncounterDetail
                encounterId={selectedEncounterId}
                onClose={() => setSelectedEncounterId(null)}
              />
            ) : (
              <EncountersList
                patientId={patientId}
                staffId={user?.id}
                onSelectEncounter={(encounter) => {
                  setSelectedEncounterId(encounter.id)
                }}
              />
            )}
          </TabPanel>

          {/* Вкладка: Все документы */}
          <TabPanel value={activeTab} index={1}>
            <ClinicalDocumentsView 
              initialDocumentId={documentIdFromQuery || undefined}
              initialPatientId={patientIdFromQuery || patientId || undefined}
            />
          </TabPanel>

          {/* Вкладка: Лист назначений */}
          <TabPanel value={activeTab} index={2}>
            <OrderExecutionList
              staffId={user?.id}
              date={new Date()}
            />
          </TabPanel>

          {/* Вкладка: Режим обхода */}
          <TabPanel value={activeTab} index={3}>
            <Box sx={{ p: 0, height: '100%', overflow: 'auto' }}>
              <WardRoundPage />
            </Box>
          </TabPanel>
        </Paper>
      </Stack>
    </Box>
  )
}

