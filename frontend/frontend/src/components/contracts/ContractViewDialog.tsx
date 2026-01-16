import { useState } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  Grid,
  Tabs,
  Tab,
  Box,
  Typography,
  Divider,
} from '@mui/material'
import { Contract } from '@/services/contracts.service'
import { ReferralSource, ReferralSourceLabels, CourseType, CourseTypeLabels, DisabilityGroup, DisabilityGroupLabels, MobilityMethodLabels } from '@/types/contracts'
import { format } from 'date-fns'
import { ru } from 'date-fns/locale'

interface ContractViewDialogProps {
  open: boolean
  onClose: () => void
  contract: Contract | null
}

interface TabPanelProps {
  children?: React.ReactNode
  index: number
  value: number
}

function TabPanel(props: TabPanelProps) {
  const { children, value, index, ...other } = props
  return (
    <div role="tabpanel" hidden={value !== index} {...other}>
      {value === index && <Box sx={{ pt: 2 }}>{children}</Box>}
    </div>
  )
}

export const ContractViewDialog: React.FC<ContractViewDialogProps> = ({
  open,
  onClose,
  contract,
}) => {
  const [tabValue, setTabValue] = useState(0)

  if (!contract) return null

  return (
    <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
      <DialogTitle>
        <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">
            Просмотр договора {contract.contractNumber}
          </Typography>
          <Button onClick={onClose}>Закрыть</Button>
        </Box>
      </DialogTitle>
      <DialogContent dividers sx={{ maxHeight: 'calc(100vh - 200px)', overflowY: 'auto' }}>
        <Box sx={{ borderBottom: 1, borderColor: 'divider', mb: 2 }}>
          <Tabs value={tabValue} onChange={(_, v) => setTabValue(v)}>
            <Tab label="Основная информация" />
            <Tab label="Медицинская информация" />
            <Tab label="Процедуры" />
          </Tabs>
        </Box>

        <TabPanel value={tabValue} index={0}>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">ФИО</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.fullName}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">№ договора</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.contractNumber}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Дата договора</Typography>
              <Typography variant="body1">
                {format(new Date(contract.contractDate), 'dd.MM.yyyy', { locale: ru })}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">№</Typography>
              <Typography variant="body1">{contract.number || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">Кем направлен</Typography>
              <Typography variant="body1">
                {contract.referralSource != null && contract.referralSource > 0
                  ? ReferralSourceLabels[contract.referralSource as ReferralSource] || 'не указано'
                  : 'не указано'}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">Курс</Typography>
              <Typography variant="body1">
                {contract.courseType != null && contract.courseType > 0
                  ? CourseTypeLabels[contract.courseType as CourseType] || 'не указано'
                  : 'не указано'}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">Пол</Typography>
              <Typography variant="body1">{contract.gender === 0 ? 'Мужской' : 'Женский'}</Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">Дата рождения</Typography>
              <Typography variant="body1">
                {format(new Date(contract.dateOfBirth), 'dd.MM.yyyy', { locale: ru })}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={4}>
              <Typography variant="body2" color="text.secondary">Возраст</Typography>
              <Typography variant="body1">{contract.age || '-'}</Typography>
            </Grid>
            <Grid item xs={12}>
              <Typography variant="body2" color="text.secondary">Адрес проживания</Typography>
              <Typography variant="body1">{contract.address || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Телефон основной</Typography>
              <Typography variant="body1">{contract.primaryPhone || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Телефон дополнительный</Typography>
              <Typography variant="body1">{contract.secondaryPhone || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Район</Typography>
              <Typography variant="body1">{contract.district || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Округ</Typography>
              <Typography variant="body1">{contract.okrug || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Дееспособность</Typography>
              <Typography variant="body1">{contract.legalCapacity || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">СНИЛС</Typography>
              <Typography variant="body1">{contract.snils || '-'}</Typography>
            </Grid>
            <Grid item xs={12}>
              <Typography variant="body2" color="text.secondary">Адрес и номер поликлиники, прикрепления (с указанием филиала)</Typography>
              <Typography variant="body1">{contract.clinicAddress || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Дата акта оказанных услуг</Typography>
              <Typography variant="body1">
                {contract.serviceActDate
                  ? format(new Date(contract.serviceActDate), 'dd.MM.yyyy', { locale: ru })
                  : '-'}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Месяц закрытия</Typography>
              <Typography variant="body1">{contract.closingMonth || '-'}</Typography>
            </Grid>
          </Grid>
        </TabPanel>

        <TabPanel value={tabValue} index={1}>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Группа инвалидности</Typography>
              <Typography variant="body1">
                {contract.disabilityGroup !== undefined && contract.disabilityGroup !== null
                  ? DisabilityGroupLabels[contract.disabilityGroup as DisabilityGroup] || 'не указано'
                  : 'не указано'}
              </Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Срок действия инвалидности</Typography>
              <Typography variant="body1">
                {contract.disabilityValidityPeriod
                  ? format(new Date(contract.disabilityValidityPeriod), 'dd.MM.yyyy', { locale: ru })
                  : '-'}
              </Typography>
            </Grid>
            <Grid item xs={12}>
              <Typography variant="body2" color="text.secondary">Основной диагноз</Typography>
              <Typography variant="body1">{contract.mainDiagnosis || '-'}</Typography>
            </Grid>
            <Grid item xs={12}>
              <Typography variant="body2" color="text.secondary">Сопутствующие заболевания</Typography>
              <Typography variant="body1">{contract.concomitantDiseases || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">ЦРИ</Typography>
              <Typography variant="body1">{contract.cri || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Степень ограничения в передвижении (ИПРА)</Typography>
              <Typography variant="body1">{contract.mobilityRestriction || '-'}</Typography>
            </Grid>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">Передвигается</Typography>
              <Typography variant="body1">
                {contract.mobilityMethod != null
                  ? MobilityMethodLabels[contract.mobilityMethod] || 'не указано'
                  : 'не указано'}
              </Typography>
            </Grid>
          </Grid>
        </TabPanel>

        <TabPanel value={tabValue} index={2}>
          <Typography variant="h6" gutterBottom>
            Физиотерапия
          </Typography>
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Физиотерапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.physiotherapy}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Лазеротерапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.laserTherapy}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Магнитотерапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.magnetotherapy}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Светотерапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.lightTherapy}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Электротерапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.electrotherapy}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Дарсонвализация</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.darsonvalization}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Фонофорез</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.phonophoresis}</Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 2 }} />
          <Typography variant="h6" gutterBottom>
            Механотерапия и другие
          </Typography>
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Механотерапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.mechanotherapy}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Кинезиотейпирование</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.kinesiotaping}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">БОС-терапия</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.biofeedbackTherapy}</Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 2 }} />
          <Typography variant="h6" gutterBottom>
            Лечебная физкультура и массаж
          </Typography>
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Лечебная физкультура</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.therapeuticExercise}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Лечебный массаж</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.therapeuticMassage}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Массаж ручной</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.manualMassage}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Массаж лимфодренажный аппаратный</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.apparatusLymphaticDrainageMassage}</Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 2 }} />
          <Typography variant="h6" gutterBottom>
            Логопедическая помощь
          </Typography>
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Логопедическая помощь (всего)</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.logopedicAssistanceTotal}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Логопедическое обследование</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.logopedicExamination}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Логопедическая занятие</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.logopedicSession}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Логопедический массаж</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.logopedicMassage}</Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 2 }} />
          <Typography variant="h6" gutterBottom>
            Диагностика и оценка
          </Typography>
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Наблюдение</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.observation}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Оценка изменения состояния здоровья</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.healthStatusAssessment}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Диагностика возможностей инвалида</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.disabilityCapabilitiesDiagnosis}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">ЭКГ</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.ecg}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Восстановление навыков самообслуживания</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.selfCareSkillsRestoration}</Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 2 }} />
          <Typography variant="h6" gutterBottom>
            Психологическая помощь и консультирование
          </Typography>
          <Grid container spacing={2} sx={{ mb: 3 }}>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Социально-средовое консультирование</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.socioEnvironmentalCounseling}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Педагогическое просвещение</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.pedagogicalEducation}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Психологическое консультирование</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.psychologicalCounseling}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Психологическая диагностика</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.psychologicalDiagnostics}</Typography>
            </Grid>
            <Grid item xs={6} sm={4} md={3}>
              <Typography variant="body2" color="text.secondary">Психологическая коррекция</Typography>
              <Typography variant="body1" fontWeight="medium">{contract.psychologicalCorrection}</Typography>
            </Grid>
          </Grid>

          <Divider sx={{ my: 2 }} />
          <Typography variant="h6" gutterBottom>
            Итоги
          </Typography>
          <Grid container spacing={2}>
            <Grid item xs={12} sm={6}>
              <Typography variant="body2" color="text.secondary">ИТОГО (количество курсов)</Typography>
              <Typography variant="h6" color="primary" fontWeight="bold">
                {contract.totalCourses}
              </Typography>
            </Grid>
          </Grid>
        </TabPanel>
      </DialogContent>
      <DialogActions>
        <Button onClick={onClose}>Закрыть</Button>
      </DialogActions>
    </Dialog>
  )
}


