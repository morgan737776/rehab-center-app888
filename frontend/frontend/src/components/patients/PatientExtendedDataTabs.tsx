import { useState } from 'react'
import {
  Box,
  Typography,
  Tabs,
  Tab,
  Button,
  Table,
  TableBody,
  TableCell,
  TableContainer,
  TableHead,
  TableRow,
  Paper,
  IconButton,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  TextField,
  Grid,
  MenuItem,
  Chip,
} from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import { useQuery, useQueryClient, useMutation } from '@tanstack/react-query'
import {
  patientFamilyMembersService,
  patientHospitalizationsService,
  patientSurgeriesService,
  patientTSRsService,
  patientEventsService,
  PatientFamilyMemberDto,
  PatientHospitalizationDto,
  PatientSurgeryDto,
  PatientTSRDto,
  PatientEventDto,
  CreatePatientFamilyMemberDto,
  CreatePatientHospitalizationDto,
  CreatePatientSurgeryDto,
  CreatePatientTSRDto,
  CreatePatientEventDto,
} from '@/services/patientExtended.service'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div role="tabpanel" hidden={value !== index} {...other}>
      {value === index && <Box sx={{ p: 3 }}>{children}</Box>}
    </div>
  )
}

interface PatientExtendedDataTabsProps {
  patientId: string
}

export const PatientExtendedDataTabs = ({ patientId }: PatientExtendedDataTabsProps) => {
  const [activeTab, setActiveTab] = useState(0)
  const queryClient = useQueryClient()

  // Запросы данных
  const { data: familyMembers = [] } = useQuery({
    queryKey: ['patient-family-members', patientId],
    queryFn: () => patientFamilyMembersService.getAll(patientId),
  })

  const { data: hospitalizations = [] } = useQuery({
    queryKey: ['patient-hospitalizations', patientId],
    queryFn: () => patientHospitalizationsService.getAll(patientId),
  })

  const { data: surgeries = [] } = useQuery({
    queryKey: ['patient-surgeries', patientId],
    queryFn: () => patientSurgeriesService.getAll(patientId),
  })

  const { data: tsrs = [] } = useQuery({
    queryKey: ['patient-tsrs', patientId],
    queryFn: () => patientTSRsService.getAll(patientId),
  })

  const { data: events = [] } = useQuery({
    queryKey: ['patient-events', patientId],
    queryFn: () => patientEventsService.getAll(patientId),
  })

  return (
    <Box>
      <Tabs value={activeTab} onChange={(_, newValue) => setActiveTab(newValue)}>
        <Tab label="Члены семьи" />
        <Tab label="Госпитализации" />
        <Tab label="Операции" />
        <Tab label="ТСР" />
        <Tab label="События" />
      </Tabs>

      <TabPanel value={activeTab} index={0}>
        <FamilyMembersTab patientId={patientId} members={familyMembers} />
      </TabPanel>

      <TabPanel value={activeTab} index={1}>
        <HospitalizationsTab patientId={patientId} hospitalizations={hospitalizations} />
      </TabPanel>

      <TabPanel value={activeTab} index={2}>
        <SurgeriesTab patientId={patientId} surgeries={surgeries} />
      </TabPanel>

      <TabPanel value={activeTab} index={3}>
        <TSRsTab patientId={patientId} tsrs={tsrs} />
      </TabPanel>

      <TabPanel value={activeTab} index={4}>
        <EventsTab patientId={patientId} events={events} />
      </TabPanel>
    </Box>
  )
}

// Компонент для членов семьи
const FamilyMembersTab = ({ patientId, members }: { patientId: string; members: PatientFamilyMemberDto[] }) => {
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editingMember, setEditingMember] = useState<PatientFamilyMemberDto | null>(null)
  const queryClient = useQueryClient()

  const deleteMutation = useMutation({
    mutationFn: (id: string) => patientFamilyMembersService.delete(patientId, id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['patient-family-members', patientId] })
    },
  })

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', mb: 2 }}>
        <Typography variant="h6">Члены семьи</Typography>
        <Button
          variant="contained"
          startIcon={<AddIcon />}
          onClick={() => {
            setEditingMember(null)
            setDialogOpen(true)
          }}
        >
          Добавить
        </Button>
      </Box>

      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>ФИО</TableCell>
              <TableCell>Родство</TableCell>
              <TableCell>Телефон</TableCell>
              <TableCell>Email</TableCell>
              <TableCell>Приоритет</TableCell>
              <TableCell>Действия</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {members.map((member) => (
              <TableRow key={member.id}>
                <TableCell>{member.fullName}</TableCell>
                <TableCell>{member.relation}</TableCell>
                <TableCell>{member.phone || '-'}</TableCell>
                <TableCell>{member.email || '-'}</TableCell>
                <TableCell>
                  <Chip
                    label={
                      member.priority === 0
                        ? 'Основной'
                        : member.priority === 1
                        ? 'Резервный'
                        : 'Экстренный'
                    }
                    size="small"
                    color={member.priority === 0 ? 'primary' : member.priority === 2 ? 'error' : 'default'}
                  />
                </TableCell>
                <TableCell>
                  <IconButton
                    size="small"
                    onClick={() => {
                      setEditingMember(member)
                      setDialogOpen(true)
                    }}
                  >
                    <EditIcon />
                  </IconButton>
                  <IconButton
                    size="small"
                    onClick={() => {
                      if (confirm('Удалить члена семьи?')) {
                        deleteMutation.mutate(member.id)
                      }
                    }}
                  >
                    <DeleteIcon />
                  </IconButton>
                </TableCell>
              </TableRow>
            ))}
            {members.length === 0 && (
              <TableRow>
                <TableCell colSpan={6} align="center">
                  Нет данных
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>

      <FamilyMemberDialog
        open={dialogOpen}
        onClose={() => {
          setDialogOpen(false)
          setEditingMember(null)
        }}
        patientId={patientId}
        member={editingMember}
      />
    </Box>
  )
}

// Диалог для члена семьи
const FamilyMemberDialog = ({
  open,
  onClose,
  patientId,
  member,
}: {
  open: boolean
  onClose: () => void
  patientId: string
  member: PatientFamilyMemberDto | null
}) => {
  const [formData, setFormData] = useState<CreatePatientFamilyMemberDto>({
    patientId,
    fullName: '',
    relation: '',
    priority: 1,
  })
  const queryClient = useQueryClient()

  const createMutation = useMutation({
    mutationFn: (data: CreatePatientFamilyMemberDto) =>
      patientFamilyMembersService.create(patientId, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['patient-family-members', patientId] })
      onClose()
    },
  })

  const updateMutation = useMutation({
    mutationFn: (data: Partial<CreatePatientFamilyMemberDto>) =>
      patientFamilyMembersService.update(patientId, member!.id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['patient-family-members', patientId] })
      onClose()
    },
  })

  return (
    <Dialog open={open} onClose={onClose} maxWidth="sm" fullWidth>
      <DialogTitle>{member ? 'Редактировать члена семьи' : 'Добавить члена семьи'}</DialogTitle>
      <DialogContent>
        <Grid container spacing={2} sx={{ mt: 1 }}>
          <Grid item xs={12}>
            <TextField
              fullWidth
              required
              label="ФИО"
              value={formData.fullName}
              onChange={(e) => setFormData({ ...formData, fullName: e.target.value })}
            />
          </Grid>
          <Grid item xs={12}>
            <TextField
              fullWidth
              required
              label="Родство"
              value={formData.relation}
              onChange={(e) => setFormData({ ...formData, relation: e.target.value })}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Дата рождения"
              type="date"
              value={formData.dateOfBirth || ''}
              onChange={(e) => setFormData({ ...formData, dateOfBirth: e.target.value || undefined })}
              InputLabelProps={{ shrink: true }}
            />
          </Grid>
          <Grid item xs={12} sm={6}>
            <TextField
              fullWidth
              label="Телефон"
              value={formData.phone || ''}
              onChange={(e) => setFormData({ ...formData, phone: e.target.value || undefined })}
            />
          </Grid>
          <Grid item xs={12}>
            <TextField
              fullWidth
              label="Email"
              type="email"
              value={formData.email || ''}
              onChange={(e) => setFormData({ ...formData, email: e.target.value || undefined })}
            />
          </Grid>
          <Grid item xs={12}>
            <TextField
              fullWidth
              select
              label="Приоритет"
              value={formData.priority || 1}
              onChange={(e) => setFormData({ ...formData, priority: Number(e.target.value) })}
            >
              <MenuItem value={0}>Основной</MenuItem>
              <MenuItem value={1}>Резервный</MenuItem>
              <MenuItem value={2}>Экстренный</MenuItem>
            </TextField>
          </Grid>
        </Grid>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Отмена</Button>
        <Button
          variant="contained"
          onClick={() => {
            if (member) {
              updateMutation.mutate(formData)
            } else {
              createMutation.mutate(formData)
            }
          }}
        >
          Сохранить
        </Button>
      </DialogActions>
    </Dialog>
  )
}

// Компоненты для остальных вкладок (упрощенные версии)
const HospitalizationsTab = ({
  patientId,
  hospitalizations,
}: {
  patientId: string
  hospitalizations: PatientHospitalizationDto[]
}) => {
  return (
    <Box>
      <Typography variant="h6" gutterBottom>
        История госпитализаций
      </Typography>
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Дата поступления</TableCell>
              <TableCell>Дата выписки</TableCell>
              <TableCell>Учреждение</TableCell>
              <TableCell>Причина</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {hospitalizations.map((h) => (
              <TableRow key={h.id}>
                <TableCell>{format(new Date(h.admissionDate), 'dd.MM.yyyy', { locale: ru })}</TableCell>
                <TableCell>
                  {h.dischargeDate ? format(new Date(h.dischargeDate), 'dd.MM.yyyy', { locale: ru }) : '-'}
                </TableCell>
                <TableCell>{h.medicalInstitution}</TableCell>
                <TableCell>{h.reason}</TableCell>
              </TableRow>
            ))}
            {hospitalizations.length === 0 && (
              <TableRow>
                <TableCell colSpan={4} align="center">
                  Нет данных
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}

const SurgeriesTab = ({ patientId, surgeries }: { patientId: string; surgeries: PatientSurgeryDto[] }) => {
  return (
    <Box>
      <Typography variant="h6" gutterBottom>
        История операций
      </Typography>
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Дата</TableCell>
              <TableCell>Тип операции</TableCell>
              <TableCell>Учреждение</TableCell>
              <TableCell>Хирург</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {surgeries.map((s) => (
              <TableRow key={s.id}>
                <TableCell>{format(new Date(s.surgeryDate), 'dd.MM.yyyy', { locale: ru })}</TableCell>
                <TableCell>{s.surgeryType}</TableCell>
                <TableCell>{s.medicalInstitution}</TableCell>
                <TableCell>{s.surgeon || '-'}</TableCell>
              </TableRow>
            ))}
            {surgeries.length === 0 && (
              <TableRow>
                <TableCell colSpan={4} align="center">
                  Нет данных
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}

const TSRsTab = ({ patientId, tsrs }: { patientId: string; tsrs: PatientTSRDto[] }) => {
  return (
    <Box>
      <Typography variant="h6" gutterBottom>
        Технические средства реабилитации
      </Typography>
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Наименование</TableCell>
              <TableCell>Тип</TableCell>
              <TableCell>Дата получения</TableCell>
              <TableCell>Срок действия</TableCell>
              <TableCell>Состояние</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {tsrs.map((t) => (
              <TableRow key={t.id}>
                <TableCell>{t.name}</TableCell>
                <TableCell>{t.type}</TableCell>
                <TableCell>
                  {t.receivedDate ? format(new Date(t.receivedDate), 'dd.MM.yyyy', { locale: ru }) : '-'}
                </TableCell>
                <TableCell>
                  {t.expiryDate ? format(new Date(t.expiryDate), 'dd.MM.yyyy', { locale: ru }) : '-'}
                </TableCell>
                <TableCell>
                  <Chip
                    label={t.status}
                    size="small"
                    color={t.needsReplacement ? 'error' : 'success'}
                  />
                </TableCell>
              </TableRow>
            ))}
            {tsrs.length === 0 && (
              <TableRow>
                <TableCell colSpan={5} align="center">
                  Нет данных
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}

const EventsTab = ({ patientId, events }: { patientId: string; events: PatientEventDto[] }) => {
  const eventTypeLabels: Record<number, string> = {
    0: 'Падение',
    1: 'Обострение',
    2: 'Экстренная госпитализация',
    3: 'Вызов скорой',
    4: 'Изменение состояния',
    5: 'Другое',
  }

  return (
    <Box>
      <Typography variant="h6" gutterBottom>
        События
      </Typography>
      <TableContainer component={Paper}>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Дата</TableCell>
              <TableCell>Тип</TableCell>
              <TableCell>Описание</TableCell>
              <TableCell>Место</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {events.map((e) => (
              <TableRow key={e.id}>
                <TableCell>{format(new Date(e.eventDate), 'dd.MM.yyyy HH:mm', { locale: ru })}</TableCell>
                <TableCell>
                  <Chip label={eventTypeLabels[e.eventType] || 'Неизвестно'} size="small" />
                </TableCell>
                <TableCell>{e.description}</TableCell>
                <TableCell>{e.location || '-'}</TableCell>
              </TableRow>
            ))}
            {events.length === 0 && (
              <TableRow>
                <TableCell colSpan={4} align="center">
                  Нет данных
                </TableCell>
              </TableRow>
            )}
          </TableBody>
        </Table>
      </TableContainer>
    </Box>
  )
}



