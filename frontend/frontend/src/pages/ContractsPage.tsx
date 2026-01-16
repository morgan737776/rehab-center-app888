import { useState } from 'react'
import {
  Box,
  Typography,
  Paper,
  Tabs,
  Tab,
} from '@mui/material'
import ChildCareIcon from '@mui/icons-material/ChildCare'
import PersonIcon from '@mui/icons-material/Person'
import DirectionsCarIcon from '@mui/icons-material/DirectionsCar'
import HotelIcon from '@mui/icons-material/Hotel'
import { ContractsTable } from '@/components/contracts/ContractsTable'
import { EnhancedContractAnalytics } from '@/components/contracts/EnhancedContractAnalytics'
import { ContractType } from '@/types/contracts'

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
      id={`contracts-tabpanel-${index}`}
      aria-labelledby={`contracts-tab-${index}`}
      {...other}
    >
      {value === index && <Box sx={{ pt: 3 }}>{children}</Box>}
    </div>
  )
}

const ContractsPage = () => {
  const [tabValue, setTabValue] = useState(0)

  const contractTypes: ContractType[] = [
    ContractType.OutpatientChildren,
    ContractType.OutpatientAdults,
    ContractType.Mobile,
    ContractType.Inpatient,
  ]

  const currentContractType = contractTypes[tabValue]

  return (
    <Box sx={{ width: '100%', height: '100%', p: 3 }}>
      <Box sx={{ mb: 4 }}>
        <Typography variant="h4" component="h1" gutterBottom>
          Учет договоров
        </Typography>
        <Typography variant="body1" color="text.secondary">
          Управление договорами на оказание реабилитационных услуг
        </Typography>
      </Box>

      <Paper sx={{ width: '100%' }}>
        <Box sx={{ borderBottom: 1, borderColor: 'divider' }}>
          <Tabs
            value={tabValue}
            onChange={(_, v) => setTabValue(v)}
            aria-label="contracts tabs"
          >
            <Tab
              icon={<ChildCareIcon />}
              iconPosition="start"
              label="Нестационар дети"
              id="contracts-tab-0"
              aria-controls="contracts-tabpanel-0"
            />
            <Tab
              icon={<PersonIcon />}
              iconPosition="start"
              label="Нестационар взрослые"
              id="contracts-tab-1"
              aria-controls="contracts-tabpanel-1"
            />
            <Tab
              icon={<DirectionsCarIcon />}
              iconPosition="start"
              label="Мобильная форма реабилитации"
              id="contracts-tab-2"
              aria-controls="contracts-tabpanel-2"
            />
            <Tab
              icon={<HotelIcon />}
              iconPosition="start"
              label="Стационар"
              id="contracts-tab-3"
              aria-controls="contracts-tabpanel-3"
            />
          </Tabs>
        </Box>

        <Box sx={{ p: 3 }}>
          <TabPanel value={tabValue} index={0}>
            <EnhancedContractAnalytics contractType={currentContractType} />
            <Box sx={{ mt: 4 }}>
              <ContractsTable contractType={currentContractType} />
            </Box>
          </TabPanel>
          <TabPanel value={tabValue} index={1}>
            <EnhancedContractAnalytics contractType={currentContractType} />
            <Box sx={{ mt: 4 }}>
              <ContractsTable contractType={currentContractType} />
            </Box>
          </TabPanel>
          <TabPanel value={tabValue} index={2}>
            <EnhancedContractAnalytics contractType={currentContractType} />
            <Box sx={{ mt: 4 }}>
              <ContractsTable contractType={currentContractType} />
            </Box>
          </TabPanel>
          <TabPanel value={tabValue} index={3}>
            <EnhancedContractAnalytics contractType={currentContractType} />
            <Box sx={{ mt: 4 }}>
              <ContractsTable contractType={currentContractType} />
            </Box>
          </TabPanel>
        </Box>
      </Paper>
    </Box>
  )
}

export default ContractsPage

