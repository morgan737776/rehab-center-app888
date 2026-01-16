import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  FormControl,
  InputLabel,
  Select,
  MenuItem,
  Autocomplete,
  Tabs,
  Tab,
  Box,
  Typography,
  Divider,
} from '@mui/material'
import { DatePicker } from '@mui/x-date-pickers/DatePicker'
import { LocalizationProvider } from '@mui/x-date-pickers/LocalizationProvider'
import { AdapterDateFns } from '@mui/x-date-pickers/AdapterDateFns'
import { ru } from 'date-fns/locale'
import { differenceInYears, parseISO } from 'date-fns'
import { Contract, CreateContractDto } from '@/services/contracts.service'
import { ContractType, ReferralSource, CourseType, DisabilityGroup, MobilityMethod, ReferralSourceLabels, CourseTypeLabels, DisabilityGroupLabels, MobilityMethodLabels } from '@/types/contracts'
import { useQuery } from '@tanstack/react-query'
import { patientsService } from '@/services/patients.service'
import { emkService } from '@/services/emk.service'

interface ContractFormDialogProps {
  open: boolean
  onClose: () => void
  onSubmit: (dto: CreateContractDto) => void
  editingContract: Contract | null
  contractType: ContractType
  isSubmitting: boolean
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

export const ContractFormDialog: React.FC<ContractFormDialogProps> = ({
  open,
  onClose,
  onSubmit,
  editingContract,
  contractType,
  isSubmitting,
}) => {
  const [tabValue, setTabValue] = useState(0)
  const [formData, setFormData] = useState<CreateContractDto>({
    type: contractType,
    number: undefined,
    referralSource: ReferralSource.MGCR,
    patientId: undefined,
    fullName: '',
    contractNumber: '',
    contractDate: new Date().toISOString(),
    courseType: CourseType.Primary,
    gender: 0,
    dateOfBirth: new Date().toISOString(),
    age: undefined,
    address: '',
    primaryPhone: '',
    secondaryPhone: '',
    district: '',
    okrug: '',
    legalCapacity: '',
    disabilityGroup: undefined,
    mainDiagnosis: '',
    concomitantDiseases: '',
    cri: '',
    disabilityValidityPeriod: undefined,
    snils: '',
    mobilityRestriction: '',
    mobilityMethod: MobilityMethod.Independent,
    clinicAddress: '',
    serviceActDate: undefined,
    closingMonth: '',
    physiotherapy: 0,
    laserTherapy: 0,
    magnetotherapy: 0,
    lightTherapy: 0,
    electrotherapy: 0,
    darsonvalization: 0,
    phonophoresis: 0,
    mechanotherapy: 0,
    kinesiotaping: 0,
    biofeedbackTherapy: 0,
    therapeuticExercise: 0,
    therapeuticMassage: 0,
    manualMassage: 0,
    apparatusLymphaticDrainageMassage: 0,
    logopedicAssistanceTotal: 0,
    logopedicExamination: 0,
    logopedicSession: 0,
    logopedicMassage: 0,
    observation: 0,
    healthStatusAssessment: 0,
    disabilityCapabilitiesDiagnosis: 0,
    ecg: 0,
    selfCareSkillsRestoration: 0,
    socioEnvironmentalCounseling: 0,
    pedagogicalEducation: 0,
    psychologicalCounseling: 0,
    psychologicalDiagnostics: 0,
    psychologicalCorrection: 0,
    totalCourses: 0,
  })

  const { data: patientsData } = useQuery({
    queryKey: ['patients', 'all'],
    queryFn: () => patientsService.getAll({ page: 1, pageSize: 1000 }),
    enabled: open,
  })

  // Обрабатываем разные форматы ответа API
  const patients = Array.isArray(patientsData) 
    ? patientsData 
    : (patientsData as any)?.data || []

  useEffect(() => {
    if (editingContract) {
      // Конвертируем строковые значения enum в числовые
      const getReferralSource = (value: any): number => {
        if (typeof value === 'number') return value
        if (typeof value === 'string') {
          const sourceMap: Record<string, number> = { 'MGCR': 1, 'KCMR': 2, 'LZ': 3, 'ByQuota': 4 }
          return sourceMap[value] || ReferralSource.MGCR
        }
        return ReferralSource.MGCR
      }

      const getCourseType = (value: any): number => {
        if (typeof value === 'number') return value
        if (typeof value === 'string') {
          const typeMap: Record<string, number> = { 'Primary': 1, 'Repeat': 2 }
          return typeMap[value] || CourseType.Primary
        }
        return CourseType.Primary
      }

      const getGender = (value: any): number => {
        if (typeof value === 'number') return value
        if (typeof value === 'string') {
          const genderMap: Record<string, number> = { 'Male': 0, 'Female': 1 }
          return genderMap[value] || 0
        }
        return 0
      }

      setFormData({
        type: editingContract.type,
        number: editingContract.number,
        referralSource: getReferralSource(editingContract.referralSource),
        patientId: editingContract.patientId,
        fullName: editingContract.fullName,
        contractNumber: editingContract.contractNumber,
        contractDate: editingContract.contractDate,
        courseType: getCourseType(editingContract.courseType),
        gender: getGender(editingContract.gender),
        dateOfBirth: editingContract.dateOfBirth,
        age: editingContract.age,
        address: editingContract.address || '',
        primaryPhone: editingContract.primaryPhone || '',
        secondaryPhone: editingContract.secondaryPhone || '',
        district: editingContract.district || '',
        okrug: editingContract.okrug || '',
        legalCapacity: editingContract.legalCapacity || '',
        disabilityGroup: editingContract.disabilityGroup,
        mainDiagnosis: editingContract.mainDiagnosis || '',
        concomitantDiseases: editingContract.concomitantDiseases || '',
        cri: editingContract.cri || '',
        disabilityValidityPeriod: editingContract.disabilityValidityPeriod,
        snils: editingContract.snils || '',
        mobilityRestriction: editingContract.mobilityRestriction || '',
        mobilityMethod: editingContract.mobilityMethod,
        clinicAddress: editingContract.clinicAddress || '',
        serviceActDate: editingContract.serviceActDate,
        closingMonth: editingContract.closingMonth || '',
        physiotherapy: editingContract.physiotherapy ?? 0,
        laserTherapy: editingContract.laserTherapy ?? 0,
        magnetotherapy: editingContract.magnetotherapy ?? 0,
        lightTherapy: editingContract.lightTherapy ?? 0,
        electrotherapy: editingContract.electrotherapy ?? 0,
        darsonvalization: editingContract.darsonvalization ?? 0,
        phonophoresis: editingContract.phonophoresis ?? 0,
        mechanotherapy: editingContract.mechanotherapy ?? 0,
        kinesiotaping: editingContract.kinesiotaping ?? 0,
        biofeedbackTherapy: editingContract.biofeedbackTherapy ?? 0,
        therapeuticExercise: editingContract.therapeuticExercise ?? 0,
        therapeuticMassage: editingContract.therapeuticMassage ?? 0,
        manualMassage: editingContract.manualMassage ?? 0,
        apparatusLymphaticDrainageMassage: editingContract.apparatusLymphaticDrainageMassage ?? 0,
        logopedicAssistanceTotal: editingContract.logopedicAssistanceTotal ?? 0,
        logopedicExamination: editingContract.logopedicExamination ?? 0,
        logopedicSession: editingContract.logopedicSession ?? 0,
        logopedicMassage: editingContract.logopedicMassage ?? 0,
        observation: editingContract.observation ?? 0,
        healthStatusAssessment: editingContract.healthStatusAssessment ?? 0,
        disabilityCapabilitiesDiagnosis: editingContract.disabilityCapabilitiesDiagnosis ?? 0,
        ecg: editingContract.ecg ?? 0,
        selfCareSkillsRestoration: editingContract.selfCareSkillsRestoration ?? 0,
        socioEnvironmentalCounseling: editingContract.socioEnvironmentalCounseling ?? 0,
        pedagogicalEducation: editingContract.pedagogicalEducation ?? 0,
        psychologicalCounseling: editingContract.psychologicalCounseling ?? 0,
        psychologicalDiagnostics: editingContract.psychologicalDiagnostics ?? 0,
        psychologicalCorrection: editingContract.psychologicalCorrection ?? 0,
        totalCourses: editingContract.totalCourses ?? 0,
      })
    } else {
      setFormData({
        type: contractType,
        number: undefined,
        referralSource: ReferralSource.MGCR,
        patientId: undefined,
        fullName: '',
        contractNumber: '',
        contractDate: new Date().toISOString(),
        courseType: CourseType.Primary,
        gender: 0,
        dateOfBirth: new Date().toISOString(),
        age: undefined,
        address: '',
        primaryPhone: '',
        secondaryPhone: '',
        district: '',
        okrug: '',
        legalCapacity: '',
        disabilityGroup: undefined,
        mainDiagnosis: '',
        concomitantDiseases: '',
        cri: '',
        disabilityValidityPeriod: undefined,
        snils: '',
        mobilityRestriction: '',
        mobilityMethod: MobilityMethod.Independent,
        clinicAddress: '',
        serviceActDate: undefined,
        closingMonth: '',
        physiotherapy: 0,
        laserTherapy: 0,
        magnetotherapy: 0,
        lightTherapy: 0,
        electrotherapy: 0,
        darsonvalization: 0,
        phonophoresis: 0,
        mechanotherapy: 0,
        kinesiotaping: 0,
        biofeedbackTherapy: 0,
        therapeuticExercise: 0,
        therapeuticMassage: 0,
        manualMassage: 0,
        apparatusLymphaticDrainageMassage: 0,
        logopedicAssistanceTotal: 0,
        logopedicExamination: 0,
        logopedicSession: 0,
        logopedicMassage: 0,
        observation: 0,
        healthStatusAssessment: 0,
        disabilityCapabilitiesDiagnosis: 0,
        ecg: 0,
        selfCareSkillsRestoration: 0,
        socioEnvironmentalCounseling: 0,
        pedagogicalEducation: 0,
        psychologicalCounseling: 0,
        psychologicalDiagnostics: 0,
        psychologicalCorrection: 0,
        totalCourses: 0,
      })
    }
  }, [editingContract, contractType, open])

  // Автоматический расчет возраста при изменении даты рождения
  useEffect(() => {
    if (formData.dateOfBirth) {
      try {
        const birthDate = typeof formData.dateOfBirth === 'string' 
          ? parseISO(formData.dateOfBirth) 
          : new Date(formData.dateOfBirth)
        const today = new Date()
        const age = differenceInYears(today, birthDate)
        if (age >= 0 && (formData.age === undefined || Math.abs(age - (formData.age || 0)) > 0)) {
          setFormData((prev) => ({ ...prev, age }))
        }
      } catch (error) {
        console.warn('Ошибка расчета возраста:', error)
      }
    } else if (!formData.dateOfBirth) {
      // Сбрасываем возраст, если дата рождения удалена
      if (formData.age !== undefined) {
        setFormData((prev) => ({ ...prev, age: undefined }))
      }
    }
  }, [formData.dateOfBirth])

  const handleChange = (field: keyof CreateContractDto) => (
    e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement> | any
  ) => {
    const value = e.target?.value ?? e
    setFormData((prev) => ({ ...prev, [field]: value }))
  }

  const handleDateChange = (field: 'contractDate' | 'dateOfBirth' | 'disabilityValidityPeriod' | 'serviceActDate') => 
    (date: Date | null) => {
      setFormData((prev) => {
        const newData = { ...prev, [field]: date ? date.toISOString() : undefined }
        // Автоматически рассчитываем возраст при изменении даты рождения
        if (field === 'dateOfBirth' && date) {
          const today = new Date()
          const age = differenceInYears(today, date)
          newData.age = age >= 0 ? age : undefined
        } else if (field === 'dateOfBirth' && !date) {
          newData.age = undefined
        }
        return newData
      })
    }

  const handlePatientSelect = async (patient: any) => {
    if (patient) {
      const today = new Date()
      // Автозаполнение из данных пациента
      const patientDateOfBirth = patient.dateOfBirth
      const patientAge = patientDateOfBirth ? differenceInYears(today, parseISO(patientDateOfBirth)) : undefined
      
      const updatedData: Partial<CreateContractDto> = {
        patientId: patient.id,
        fullName: `${patient.lastName} ${patient.firstName} ${patient.middleName || ''}`.trim(),
        dateOfBirth: patientDateOfBirth,
        age: patientAge,
        gender: patient.gender || 0,
        address: patient.address || '',
        primaryPhone: patient.phone || '',
        snils: patient.snils || '',
      }

      // Если у пациента есть ExternalEMKId, получаем данные из ЭМК для автозаполнения
      // Проверяем наличие externalEMKId в разных возможных форматах (camelCase и PascalCase)
      const externalEMKId = patient.externalEMKId || (patient as any).ExternalEMKId
      if (externalEMKId) {
        try {
          console.log('Получение данных из ЭМК для пациента:', externalEMKId)
          const emkData = await emkService.getPatientData(externalEMKId)
          if (emkData) {
            console.log('Данные из ЭМК получены:', emkData)
            // Автозаполнение из ЭМК
            const emkToday = new Date()
            const emkDateOfBirth = emkData.dateOfBirth
            const emkAge = emkDateOfBirth ? differenceInYears(emkToday, parseISO(emkDateOfBirth)) : undefined
            
            updatedData.fullName = `${emkData.lastName} ${emkData.firstName} ${emkData.middleName || ''}`.trim()
            updatedData.dateOfBirth = emkDateOfBirth
            updatedData.age = emkAge
            updatedData.gender = emkData.gender === 'Male' ? 0 : emkData.gender === 'Female' ? 1 : (updatedData.gender || 0)
            updatedData.snils = emkData.snils || updatedData.snils || ''
            updatedData.address = emkData.address || updatedData.address || ''
            updatedData.primaryPhone = emkData.phone || updatedData.primaryPhone || ''
            
            // Автозаполнение диагнозов из ЭМК
            if (emkData.diagnoses && emkData.diagnoses.length > 0) {
              const mainDiagnosis = emkData.diagnoses[0]
              updatedData.mainDiagnosis = `${mainDiagnosis.code} - ${mainDiagnosis.name}`
              if (emkData.diagnoses.length > 1) {
                updatedData.concomitantDiseases = emkData.diagnoses.slice(1)
                  .map((d: any) => `${d.code} - ${d.name}`)
                  .join('; ')
              } else {
                updatedData.concomitantDiseases = ''
              }
            }
          }
        } catch (error) {
          console.warn('Не удалось получить данные из ЭМК:', error)
          // Продолжаем с локальными данными пациента
        }
      } else {
        console.log('ExternalEMKId не найден для пациента:', patient.id, 'Доступные поля:', Object.keys(patient))
      }

      setFormData((prev) => ({ ...prev, ...updatedData }))
    } else {
      setFormData((prev) => ({ ...prev, patientId: undefined }))
    }
  }

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault()
    if (!formData.fullName.trim()) {
      alert('ФИО обязательно для заполнения')
      return
    }
    if (!formData.contractNumber.trim()) {
      alert('Номер договора обязателен для заполнения')
      return
    }
    
    // Убеждаемся, что все поля передаются, включая процедуры и итоги
    // Конвертируем enum значения в числа, если они строки
    const submitData: CreateContractDto = {
      type: formData.type,
      number: formData.number ?? undefined,
      referralSource: (typeof formData.referralSource === 'number' 
        ? formData.referralSource 
        : (typeof formData.referralSource === 'string' 
          ? ({ 'MGCR': 1, 'KCMR': 2, 'LZ': 3, 'ByQuota': 4 }[formData.referralSource] || 1)
          : ReferralSource.MGCR)) as number,
      patientId: formData.patientId ?? undefined,
      fullName: formData.fullName,
      contractNumber: formData.contractNumber,
      contractDate: formData.contractDate,
      courseType: (typeof formData.courseType === 'number' 
        ? formData.courseType 
        : (typeof formData.courseType === 'string' 
          ? ({ 'Primary': 1, 'Repeat': 2 }[formData.courseType] || 1)
          : CourseType.Primary)) as number,
      gender: (typeof formData.gender === 'number' 
        ? formData.gender 
        : (typeof formData.gender === 'string' 
          ? ({ 'Male': 0, 'Female': 1 }[formData.gender] || 0)
          : 0)) as number,
      dateOfBirth: formData.dateOfBirth,
      age: formData.age ?? undefined,
      address: formData.address || undefined,
      primaryPhone: formData.primaryPhone || undefined,
      secondaryPhone: formData.secondaryPhone || undefined,
      district: formData.district || undefined,
      okrug: formData.okrug || undefined,
      legalCapacity: formData.legalCapacity || undefined,
      disabilityGroup: formData.disabilityGroup ?? undefined,
      mainDiagnosis: formData.mainDiagnosis || undefined,
      concomitantDiseases: formData.concomitantDiseases || undefined,
      cri: formData.cri || undefined,
      disabilityValidityPeriod: formData.disabilityValidityPeriod ?? undefined,
      snils: formData.snils || undefined,
      mobilityRestriction: formData.mobilityRestriction || undefined,
      mobilityMethod: formData.mobilityMethod ?? MobilityMethod.Independent,
      clinicAddress: formData.clinicAddress || undefined,
      serviceActDate: formData.serviceActDate ?? undefined,
      closingMonth: formData.closingMonth || undefined,
      // Явно указываем все поля процедур с гарантией числового значения
      physiotherapy: Number(formData.physiotherapy) || 0,
      laserTherapy: Number(formData.laserTherapy) || 0,
      magnetotherapy: Number(formData.magnetotherapy) || 0,
      lightTherapy: Number(formData.lightTherapy) || 0,
      electrotherapy: Number(formData.electrotherapy) || 0,
      darsonvalization: Number(formData.darsonvalization) || 0,
      phonophoresis: Number(formData.phonophoresis) || 0,
      mechanotherapy: Number(formData.mechanotherapy) || 0,
      kinesiotaping: Number(formData.kinesiotaping) || 0,
      biofeedbackTherapy: Number(formData.biofeedbackTherapy) || 0,
      therapeuticExercise: Number(formData.therapeuticExercise) || 0,
      therapeuticMassage: Number(formData.therapeuticMassage) || 0,
      manualMassage: Number(formData.manualMassage) || 0,
      apparatusLymphaticDrainageMassage: Number(formData.apparatusLymphaticDrainageMassage) || 0,
      logopedicAssistanceTotal: Number(formData.logopedicAssistanceTotal) || 0,
      logopedicExamination: Number(formData.logopedicExamination) || 0,
      logopedicSession: Number(formData.logopedicSession) || 0,
      logopedicMassage: Number(formData.logopedicMassage) || 0,
      observation: Number(formData.observation) || 0,
      healthStatusAssessment: Number(formData.healthStatusAssessment) || 0,
      disabilityCapabilitiesDiagnosis: Number(formData.disabilityCapabilitiesDiagnosis) || 0,
      ecg: Number(formData.ecg) || 0,
      selfCareSkillsRestoration: Number(formData.selfCareSkillsRestoration) || 0,
      socioEnvironmentalCounseling: Number(formData.socioEnvironmentalCounseling) || 0,
      pedagogicalEducation: Number(formData.pedagogicalEducation) || 0,
      psychologicalCounseling: Number(formData.psychologicalCounseling) || 0,
      psychologicalDiagnostics: Number(formData.psychologicalDiagnostics) || 0,
      psychologicalCorrection: Number(formData.psychologicalCorrection) || 0,
      totalCourses: Number(formData.totalCourses) || 0,
    }
    
    console.log('Отправка данных договора:', submitData)
    onSubmit(submitData)
  }

  // ИТОГО КУРСОВ - заполняется только вручную сотрудником, не рассчитывается автоматически
  // Функция calculateTotalCourses и useEffect для автоматического расчета удалены

  return (
    <LocalizationProvider dateAdapter={AdapterDateFns} adapterLocale={ru}>
      <Dialog open={open} onClose={onClose} maxWidth="lg" fullWidth>
        <form onSubmit={handleSubmit}>
          <DialogTitle>
            {editingContract ? 'Редактировать договор' : 'Добавить договор'}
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
                <Grid item xs={12}>
                  <Autocomplete
                    options={patients}
                    getOptionLabel={(option) =>
                      `${option.lastName} ${option.firstName} ${option.middleName || ''}`.trim()
                    }
                    value={patients.find((p) => p.id === formData.patientId) || null}
                    onChange={(_, value) => {
                      handlePatientSelect(value).catch(err => {
                        console.error('Ошибка при выборе пациента:', err)
                      })
                    }}
                    renderInput={(params) => (
                      <TextField {...params} label="Пациент (автозаполнение из ЭМК)" helperText="При выборе пациента данные автоматически заполняются из ЭМК, если доступно" />
                    )}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="ФИО *"
                    required
                    value={formData.fullName}
                    onChange={handleChange('fullName')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="№ договора *"
                    required
                    value={formData.contractNumber}
                    onChange={handleChange('contractNumber')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <DatePicker
                    label="Дата договора *"
                    value={formData.contractDate ? new Date(formData.contractDate) : null}
                    onChange={handleDateChange('contractDate')}
                    slotProps={{ textField: { fullWidth: true, required: true } }}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    type="number"
                    label="№"
                    value={formData.number || ''}
                    onChange={handleChange('number')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <FormControl fullWidth>
                    <InputLabel>Кем направлен *</InputLabel>
                    <Select
                      value={formData.referralSource}
                      onChange={handleChange('referralSource')}
                      label="Кем направлен *"
                    >
                      {Object.entries(ReferralSourceLabels).map(([key, label]) => (
                        <MenuItem key={key} value={parseInt(key)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} sm={4}>
                  <FormControl fullWidth>
                    <InputLabel>Курс *</InputLabel>
                    <Select
                      value={formData.courseType}
                      onChange={handleChange('courseType')}
                      label="Курс *"
                    >
                      {Object.entries(CourseTypeLabels).map(([key, label]) => (
                        <MenuItem key={key} value={parseInt(key)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} sm={4}>
                  <FormControl fullWidth>
                    <InputLabel>Пол *</InputLabel>
                    <Select
                      value={formData.gender}
                      onChange={handleChange('gender')}
                      label="Пол *"
                    >
                      <MenuItem value={0}>Мужской</MenuItem>
                      <MenuItem value={1}>Женский</MenuItem>
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} sm={4}>
                  <DatePicker
                    label="Дата рождения *"
                    value={formData.dateOfBirth ? new Date(formData.dateOfBirth) : null}
                    onChange={handleDateChange('dateOfBirth')}
                    slotProps={{ textField: { fullWidth: true, required: true } }}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Возраст"
                    value={formData.age || ''}
                    onChange={handleChange('age')}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Адрес проживания"
                    value={formData.address}
                    onChange={handleChange('address')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Телефон основной"
                    value={formData.primaryPhone}
                    onChange={handleChange('primaryPhone')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Телефон дополнительный"
                    value={formData.secondaryPhone}
                    onChange={handleChange('secondaryPhone')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Район"
                    value={formData.district}
                    onChange={handleChange('district')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Округ"
                    value={formData.okrug}
                    onChange={handleChange('okrug')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Дееспособность"
                    value={formData.legalCapacity}
                    onChange={handleChange('legalCapacity')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="СНИЛС"
                    value={formData.snils}
                    onChange={handleChange('snils')}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Адрес и номер поликлиники, прикрепления (с указанием филиала)"
                    value={formData.clinicAddress}
                    onChange={handleChange('clinicAddress')}
                    multiline
                    rows={2}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <DatePicker
                    label="Дата акта оказанных услуг"
                    value={formData.serviceActDate ? new Date(formData.serviceActDate) : null}
                    onChange={handleDateChange('serviceActDate')}
                    slotProps={{ textField: { fullWidth: true } }}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Месяц закрытия"
                    value={formData.closingMonth}
                    onChange={handleChange('closingMonth')}
                  />
                </Grid>
              </Grid>
            </TabPanel>

            <TabPanel value={tabValue} index={1}>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <FormControl fullWidth>
                    <InputLabel>Группа инвалидности</InputLabel>
                    <Select
                      value={formData.disabilityGroup ?? ''}
                      onChange={handleChange('disabilityGroup')}
                      label="Группа инвалидности"
                    >
                      <MenuItem value="">не указано</MenuItem>
                      {Object.entries(DisabilityGroupLabels).map(([key, label]) => (
                        <MenuItem key={key} value={parseInt(key)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <DatePicker
                    label="Срок действия инвалидности"
                    value={formData.disabilityValidityPeriod ? new Date(formData.disabilityValidityPeriod) : null}
                    onChange={handleDateChange('disabilityValidityPeriod')}
                    slotProps={{ textField: { fullWidth: true } }}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Основной диагноз"
                    value={formData.mainDiagnosis}
                    onChange={handleChange('mainDiagnosis')}
                    multiline
                    rows={2}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Сопутствующие заболевания"
                    value={formData.concomitantDiseases}
                    onChange={handleChange('concomitantDiseases')}
                    multiline
                    rows={2}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="ЦРИ"
                    value={formData.cri}
                    onChange={handleChange('cri')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Степень ограничения в передвижении (ИПРА)"
                    value={formData.mobilityRestriction}
                    onChange={handleChange('mobilityRestriction')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <FormControl fullWidth>
                    <InputLabel>Передвигается *</InputLabel>
                    <Select
                      value={formData.mobilityMethod}
                      onChange={handleChange('mobilityMethod')}
                      label="Передвигается *"
                    >
                      {Object.entries(MobilityMethodLabels).map(([key, label]) => (
                        <MenuItem key={key} value={parseInt(key)}>
                          {label}
                        </MenuItem>
                      ))}
                    </Select>
                  </FormControl>
                </Grid>
              </Grid>
            </TabPanel>

            <TabPanel value={tabValue} index={2}>
              <Typography variant="h6" gutterBottom>
                Физиотерапия
              </Typography>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Физиотерапия"
                    value={formData.physiotherapy}
                    onChange={handleChange('physiotherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Лазеротерапия"
                    value={formData.laserTherapy}
                    onChange={handleChange('laserTherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Магнитотерапия"
                    value={formData.magnetotherapy}
                    onChange={handleChange('magnetotherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Светотерапия"
                    value={formData.lightTherapy}
                    onChange={handleChange('lightTherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Электротерапия"
                    value={formData.electrotherapy}
                    onChange={handleChange('electrotherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Дарсонвализация"
                    value={formData.darsonvalization}
                    onChange={handleChange('darsonvalization')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Фонофорез"
                    value={formData.phonophoresis}
                    onChange={handleChange('phonophoresis')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 2 }} />
              <Typography variant="h6" gutterBottom>
                Механотерапия и другие
              </Typography>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Механотерапия"
                    value={formData.mechanotherapy}
                    onChange={handleChange('mechanotherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Кинезиотейпирование"
                    value={formData.kinesiotaping}
                    onChange={handleChange('kinesiotaping')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="БОС-терапия"
                    value={formData.biofeedbackTherapy}
                    onChange={handleChange('biofeedbackTherapy')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 2 }} />
              <Typography variant="h6" gutterBottom>
                Лечебная физкультура и массаж
              </Typography>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Лечебная физкультура"
                    value={formData.therapeuticExercise}
                    onChange={handleChange('therapeuticExercise')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Лечебный массаж"
                    value={formData.therapeuticMassage}
                    onChange={handleChange('therapeuticMassage')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Массаж ручной"
                    value={formData.manualMassage}
                    onChange={handleChange('manualMassage')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Массаж лимфодренажный аппаратный"
                    value={formData.apparatusLymphaticDrainageMassage}
                    onChange={handleChange('apparatusLymphaticDrainageMassage')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 2 }} />
              <Typography variant="h6" gutterBottom>
                Логопедическая помощь
              </Typography>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Логопедическая помощь (всего)"
                    value={formData.logopedicAssistanceTotal}
                    onChange={handleChange('logopedicAssistanceTotal')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Логопедическое обследование"
                    value={formData.logopedicExamination}
                    onChange={handleChange('logopedicExamination')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Логопедическая занятие"
                    value={formData.logopedicSession}
                    onChange={handleChange('logopedicSession')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Логопедический массаж"
                    value={formData.logopedicMassage}
                    onChange={handleChange('logopedicMassage')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 2 }} />
              <Typography variant="h6" gutterBottom>
                Диагностика и оценка
              </Typography>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Наблюдение"
                    value={formData.observation}
                    onChange={handleChange('observation')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Оценка изменения состояния здоровья"
                    value={formData.healthStatusAssessment}
                    onChange={handleChange('healthStatusAssessment')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Диагностика возможностей инвалида"
                    value={formData.disabilityCapabilitiesDiagnosis}
                    onChange={handleChange('disabilityCapabilitiesDiagnosis')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="ЭКГ"
                    value={formData.ecg}
                    onChange={handleChange('ecg')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Восстановление навыков самообслуживания"
                    value={formData.selfCareSkillsRestoration}
                    onChange={handleChange('selfCareSkillsRestoration')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 2 }} />
              <Typography variant="h6" gutterBottom>
                Психологическая помощь и консультирование
              </Typography>
              <Grid container spacing={2} sx={{ mb: 3 }}>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Социально-средовое консультирование"
                    value={formData.socioEnvironmentalCounseling}
                    onChange={handleChange('socioEnvironmentalCounseling')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Педагогическое просвещение"
                    value={formData.pedagogicalEducation}
                    onChange={handleChange('pedagogicalEducation')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Психологическое консультирование"
                    value={formData.psychologicalCounseling}
                    onChange={handleChange('psychologicalCounseling')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Психологическая диагностика"
                    value={formData.psychologicalDiagnostics}
                    onChange={handleChange('psychologicalDiagnostics')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
                <Grid item xs={6} sm={4} md={3}>
                  <TextField
                    fullWidth
                    type="number"
                    label="Психологическая коррекция"
                    value={formData.psychologicalCorrection}
                    onChange={handleChange('psychologicalCorrection')}
                    inputProps={{ min: 0 }}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 2 }} />
              <Typography variant="h6" gutterBottom>
                Итоги
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    type="number"
                    label="ИТОГО (количество курсов)"
                    value={formData.totalCourses}
                    onChange={handleChange('totalCourses')}
                    inputProps={{ min: 0 }}
                    helperText="Заполняется вручную сотрудником"
                  />
                </Grid>
              </Grid>
            </TabPanel>
          </DialogContent>
          <DialogActions>
            <Button onClick={onClose} disabled={isSubmitting}>
              Отмена
            </Button>
            <Button type="submit" variant="contained" disabled={isSubmitting}>
              {isSubmitting ? 'Сохранение...' : editingContract ? 'Сохранить' : 'Создать'}
            </Button>
          </DialogActions>
        </form>
      </Dialog>
    </LocalizationProvider>
  )
}

