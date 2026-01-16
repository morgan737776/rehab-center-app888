import { useState, useEffect } from 'react'
import {
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Button,
  TextField,
  Grid,
  MenuItem,
  Box,
  Typography,
  Divider,
  Tabs,
  Tab,
  Checkbox,
  FormControlLabel,
} from '@mui/material'
import { PatientDto, CreatePatientDto, patientsService } from '@/services/patients.service'

interface PatientFormProps {
  open: boolean
  onClose: () => void
  onSuccess: () => void
  patientId?: string
}

interface FormData {
  firstName: string
  lastName: string
  middleName: string
  dateOfBirth: string
  gender: number
  phone: string
  email: string
  address: string
  registeredAddress: string
  actualAddress: string
  snils: string
  medicalPolicy: string
  passportSeries: string
  passportNumber: string
  passportIssuedBy: string
  passportIssueDate: string
  passportSubdivisionCode: string
  bloodType: string
  height: string
  weight: string
  medicalHistory: string
  allergies: string
  contraindications: string
  chronicDiseases: string
  currentMedications: string
  emergencyContactName: string
  emergencyContactPhone: string
  emergencyContactRelation: string
  disabilityGroup?: number
  legalCapacityStatus: number
  guardianFullName: string
  guardianRelation: string
  guardianPhone: string
  guardianPassportSeries: string
  guardianPassportNumber: string
  guardianDecisionBasis: string
  guardianDocumentNumber: string
  guardianDocumentDate: string
  // Расширенные персональные данные
  socialStatus?: number
  educationLevel?: number
  profession: string
  workplace: string
  workPosition: string
  workAddress: string
  workExperienceYears: string
  maritalStatus?: number
  childrenCount: string
  phoneSecondary: string
  phoneWork: string
  emailSecondary: string
  whatsApp: string
  telegram: string
  viber: string
  housingType?: number
  floor: string
  hasElevator?: boolean
  housingArea: string
  residentsCount: string
  housingConditions: string
  isAccessibleForDisabled?: boolean
  distanceToClinic: string
  incomeLevel?: number
  incomeSources: string
  socialBenefits: string
  hasFreeTreatmentRight?: boolean
  freeTreatmentBasis: string
  hasPrivateInsurance?: boolean
  privateInsuranceCompany: string
  allergiesDetailed: string
  foodAllergies: string
  materialAllergies: string
  drugIntolerances: string
  familyMedicalHistory: string
  geneticRisks: string
  mobilityLimitations: string
  selfCareLimitations: string
  communicationLimitations: string
  cognitiveLimitations: string
  psychologicalState: string
}

export const PatientForm = ({ open, onClose, onSuccess, patientId }: PatientFormProps) => {
  const [activeTab, setActiveTab] = useState(0)
  const [formData, setFormData] = useState<FormData>({
    firstName: '',
    lastName: '',
    middleName: '',
    dateOfBirth: '',
    gender: 0,
    phone: '',
    email: '',
    address: '',
    registeredAddress: '',
    actualAddress: '',
    snils: '',
    medicalPolicy: '',
    passportSeries: '',
    passportNumber: '',
    passportIssuedBy: '',
    passportIssueDate: '',
    passportSubdivisionCode: '',
    bloodType: '',
    height: '',
    weight: '',
    medicalHistory: '',
    allergies: '',
    contraindications: '',
    chronicDiseases: '',
    currentMedications: '',
    emergencyContactName: '',
    emergencyContactPhone: '',
    emergencyContactRelation: '',
    disabilityGroup: undefined,
    legalCapacityStatus: 0,
    guardianFullName: '',
    guardianRelation: '',
    guardianPhone: '',
    guardianPassportSeries: '',
    guardianPassportNumber: '',
    guardianDecisionBasis: '',
    guardianDocumentNumber: '',
    guardianDocumentDate: '',
    // Расширенные персональные данные
    socialStatus: undefined,
    educationLevel: undefined,
    profession: '',
    workplace: '',
    workPosition: '',
    workAddress: '',
    workExperienceYears: '',
    maritalStatus: undefined,
    childrenCount: '',
    phoneSecondary: '',
    phoneWork: '',
    emailSecondary: '',
    whatsApp: '',
    telegram: '',
    viber: '',
    housingType: undefined,
    floor: '',
    hasElevator: undefined,
    housingArea: '',
    residentsCount: '',
    housingConditions: '',
    isAccessibleForDisabled: undefined,
    distanceToClinic: '',
    incomeLevel: undefined,
    incomeSources: '',
    socialBenefits: '',
    hasFreeTreatmentRight: undefined,
    freeTreatmentBasis: '',
    hasPrivateInsurance: undefined,
    privateInsuranceCompany: '',
    allergiesDetailed: '',
    foodAllergies: '',
    materialAllergies: '',
    drugIntolerances: '',
    familyMedicalHistory: '',
    geneticRisks: '',
    mobilityLimitations: '',
    selfCareLimitations: '',
    communicationLimitations: '',
    cognitiveLimitations: '',
    psychologicalState: '',
  })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const isEdit = !!patientId

  useEffect(() => {
    if (open && patientId) {
      // Загрузка данных пациента для редактирования
      patientsService
        .getById(patientId)
        .then((patient) => {
          setFormData({
            firstName: patient.firstName,
            lastName: patient.lastName,
            middleName: patient.middleName || '',
            dateOfBirth: patient.dateOfBirth.split('T')[0],
            gender: patient.gender,
            phone: patient.phone || '',
            email: patient.email || '',
            address: patient.address || '',
            registeredAddress: patient.registeredAddress || '',
            actualAddress: patient.actualAddress || '',
            snils: patient.snils || '',
            medicalPolicy: patient.medicalPolicy || '',
            passportSeries: patient.passportSeries || '',
            passportNumber: patient.passportNumber || '',
            passportIssuedBy: patient.passportIssuedBy || '',
            passportIssueDate: patient.passportIssueDate ? patient.passportIssueDate.split('T')[0] : '',
            passportSubdivisionCode: patient.passportSubdivisionCode || '',
            bloodType: patient.bloodType || '',
            height: patient.height != null ? String(patient.height) : '',
            weight: patient.weight != null ? String(patient.weight) : '',
            medicalHistory: patient.medicalHistory || '',
            allergies: patient.allergies || '',
            contraindications: patient.contraindications || '',
            chronicDiseases: patient.chronicDiseases || '',
            currentMedications: patient.currentMedications || '',
            emergencyContactName: patient.emergencyContactName || '',
            emergencyContactPhone: patient.emergencyContactPhone || '',
            emergencyContactRelation: patient.emergencyContactRelation || '',
            disabilityGroup: patient.disabilityGroup,
            legalCapacityStatus: patient.legalCapacityStatus ?? 0,
            guardianFullName: patient.guardianFullName || '',
            guardianRelation: patient.guardianRelation || '',
            guardianPhone: patient.guardianPhone || '',
            guardianPassportSeries: patient.guardianPassportSeries || '',
            guardianPassportNumber: patient.guardianPassportNumber || '',
            guardianDecisionBasis: patient.guardianDecisionBasis || '',
            guardianDocumentNumber: patient.guardianDocumentNumber || '',
            guardianDocumentDate: patient.guardianDocumentDate ? patient.guardianDocumentDate.split('T')[0] : '',
          })
        })
        .catch((err) => setError(err.message))
    } else if (open) {
      // Сброс формы для создания
      setFormData({
        firstName: '',
        lastName: '',
        middleName: '',
        dateOfBirth: '',
        gender: 0,
        phone: '',
        email: '',
        address: '',
        registeredAddress: '',
        actualAddress: '',
        snils: '',
        medicalPolicy: '',
        passportSeries: '',
        passportNumber: '',
        passportIssuedBy: '',
        passportIssueDate: '',
        passportSubdivisionCode: '',
        bloodType: '',
        height: '',
        weight: '',
        medicalHistory: '',
        allergies: '',
        contraindications: '',
        chronicDiseases: '',
        currentMedications: '',
        emergencyContactName: '',
        emergencyContactPhone: '',
        emergencyContactRelation: '',
        disabilityGroup: undefined,
        legalCapacityStatus: 0,
        guardianFullName: '',
        guardianRelation: '',
        guardianPhone: '',
        guardianPassportSeries: '',
        guardianPassportNumber: '',
        guardianDecisionBasis: '',
        guardianDocumentNumber: '',
        guardianDocumentDate: '',
        // Расширенные персональные данные
        socialStatus: undefined,
        educationLevel: undefined,
        profession: '',
        workplace: '',
        workPosition: '',
        workAddress: '',
        workExperienceYears: '',
        maritalStatus: undefined,
        childrenCount: '',
        phoneSecondary: '',
        phoneWork: '',
        emailSecondary: '',
        whatsApp: '',
        telegram: '',
        viber: '',
        housingType: undefined,
        floor: '',
        hasElevator: undefined,
        housingArea: '',
        residentsCount: '',
        housingConditions: '',
        isAccessibleForDisabled: undefined,
        distanceToClinic: '',
        incomeLevel: undefined,
        incomeSources: '',
        socialBenefits: '',
        hasFreeTreatmentRight: undefined,
        freeTreatmentBasis: '',
        hasPrivateInsurance: undefined,
        privateInsuranceCompany: '',
        allergiesDetailed: '',
        foodAllergies: '',
        materialAllergies: '',
        drugIntolerances: '',
        familyMedicalHistory: '',
        geneticRisks: '',
        mobilityLimitations: '',
        selfCareLimitations: '',
        communicationLimitations: '',
        cognitiveLimitations: '',
        psychologicalState: '',
      })
      setError(null)
      setActiveTab(0)
    }
  }, [open, patientId])

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setLoading(true)
    setError(null)

    try {
      const data: CreatePatientDto = {
        firstName: formData.firstName,
        lastName: formData.lastName,
        middleName: formData.middleName || undefined,
        dateOfBirth: formData.dateOfBirth,
        gender: formData.gender,
        phone: formData.phone || undefined,
        email: formData.email || undefined,
        address: formData.address || undefined,
        registeredAddress: formData.registeredAddress || undefined,
        actualAddress: formData.actualAddress || undefined,
        snils: formData.snils || undefined,
        medicalPolicy: formData.medicalPolicy || undefined,
        passportSeries: formData.passportSeries || undefined,
        passportNumber: formData.passportNumber || undefined,
        passportIssuedBy: formData.passportIssuedBy || undefined,
        passportIssueDate: formData.passportIssueDate || undefined,
        passportSubdivisionCode: formData.passportSubdivisionCode || undefined,
        disabilityGroup: formData.disabilityGroup,
        legalCapacityStatus: formData.legalCapacityStatus,
        guardianFullName: formData.guardianFullName || undefined,
        guardianRelation: formData.guardianRelation || undefined,
        guardianPhone: formData.guardianPhone || undefined,
        guardianPassportSeries: formData.guardianPassportSeries || undefined,
        guardianPassportNumber: formData.guardianPassportNumber || undefined,
        guardianDecisionBasis: formData.guardianDecisionBasis || undefined,
        guardianDocumentNumber: formData.guardianDocumentNumber || undefined,
        guardianDocumentDate: formData.guardianDocumentDate || undefined,
        bloodType: formData.bloodType || undefined,
        height: formData.height ? parseFloat(formData.height) : undefined,
        weight: formData.weight ? parseFloat(formData.weight) : undefined,
        medicalHistory: formData.medicalHistory || undefined,
        allergies: formData.allergies || undefined,
        contraindications: formData.contraindications || undefined,
        chronicDiseases: formData.chronicDiseases || undefined,
        currentMedications: formData.currentMedications || undefined,
        emergencyContactName: formData.emergencyContactName || undefined,
        emergencyContactPhone: formData.emergencyContactPhone || undefined,
        emergencyContactRelation: formData.emergencyContactRelation || undefined,
        // Расширенные персональные данные
        socialStatus: formData.socialStatus,
        educationLevel: formData.educationLevel,
        profession: formData.profession || undefined,
        workplace: formData.workplace || undefined,
        workPosition: formData.workPosition || undefined,
        workAddress: formData.workAddress || undefined,
        workExperienceYears: formData.workExperienceYears ? parseInt(formData.workExperienceYears) : undefined,
        maritalStatus: formData.maritalStatus,
        childrenCount: formData.childrenCount ? parseInt(formData.childrenCount) : undefined,
        phoneSecondary: formData.phoneSecondary || undefined,
        phoneWork: formData.phoneWork || undefined,
        emailSecondary: formData.emailSecondary || undefined,
        whatsApp: formData.whatsApp || undefined,
        telegram: formData.telegram || undefined,
        viber: formData.viber || undefined,
        housingType: formData.housingType,
        floor: formData.floor ? parseInt(formData.floor) : undefined,
        hasElevator: formData.hasElevator,
        housingArea: formData.housingArea ? parseFloat(formData.housingArea) : undefined,
        residentsCount: formData.residentsCount ? parseInt(formData.residentsCount) : undefined,
        housingConditions: formData.housingConditions || undefined,
        isAccessibleForDisabled: formData.isAccessibleForDisabled,
        distanceToClinic: formData.distanceToClinic ? parseFloat(formData.distanceToClinic) : undefined,
        incomeLevel: formData.incomeLevel,
        incomeSources: formData.incomeSources || undefined,
        socialBenefits: formData.socialBenefits || undefined,
        hasFreeTreatmentRight: formData.hasFreeTreatmentRight,
        freeTreatmentBasis: formData.freeTreatmentBasis || undefined,
        hasPrivateInsurance: formData.hasPrivateInsurance,
        privateInsuranceCompany: formData.privateInsuranceCompany || undefined,
        allergiesDetailed: formData.allergiesDetailed || undefined,
        foodAllergies: formData.foodAllergies || undefined,
        materialAllergies: formData.materialAllergies || undefined,
        drugIntolerances: formData.drugIntolerances || undefined,
        familyMedicalHistory: formData.familyMedicalHistory || undefined,
        geneticRisks: formData.geneticRisks || undefined,
        mobilityLimitations: formData.mobilityLimitations || undefined,
        selfCareLimitations: formData.selfCareLimitations || undefined,
        communicationLimitations: formData.communicationLimitations || undefined,
        cognitiveLimitations: formData.cognitiveLimitations || undefined,
        psychologicalState: formData.psychologicalState || undefined,
      }

      if (isEdit && patientId) {
        await patientsService.update(patientId, data as any)
      } else {
        await patientsService.create(data)
      }
      
      onSuccess()
      onClose()
    } catch (err: any) {
      setError(err.response?.data?.message || err.message || 'Ошибка при сохранении')
    } finally {
      setLoading(false)
    }
  }

  const handleChange = (field: keyof FormData) => (
    e: React.ChangeEvent<HTMLInputElement>
  ) => {
    setFormData((prev) => ({
      ...prev,
      [field]: e.target.value,
    }))
  }

  return (
    <Dialog 
      open={open} 
      onClose={onClose} 
      maxWidth="md" 
      fullWidth
      PaperProps={{
        sx: {
          maxHeight: '90vh',
          display: 'flex',
          flexDirection: 'column',
        },
      }}
    >
      <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', maxHeight: '90vh' }}>
        <DialogTitle sx={{ flexShrink: 0 }}>
          {isEdit ? 'Редактировать пациента' : 'Добавить пациента'}
        </DialogTitle>
        <Box sx={{ borderBottom: 1, borderColor: 'divider', flexShrink: 0 }}>
          <Tabs value={activeTab} onChange={(_, newValue) => setActiveTab(newValue)}>
            <Tab label="Основные данные" />
            <Tab label="Расширенные данные" />
            <Tab label="Медицинские данные" />
          </Tabs>
        </Box>
        <DialogContent 
          dividers
          sx={{
            flex: '1 1 auto',
            overflow: 'hidden',
            padding: '0 !important',
            display: 'flex',
            flexDirection: 'column',
            minHeight: 0,
          }}
        >
          <Box
            sx={{
              flex: 1,
              overflowY: 'auto',
              overflowX: 'hidden',
              padding: '24px',
              '&::-webkit-scrollbar': {
                width: '8px',
              },
              '&::-webkit-scrollbar-track': {
                background: '#f1f1f1',
                borderRadius: '4px',
              },
              '&::-webkit-scrollbar-thumb': {
                background: '#888',
                borderRadius: '4px',
                '&:hover': {
                  background: '#555',
                },
              },
              // Для Firefox
              scrollbarWidth: 'thin',
              scrollbarColor: '#888 #f1f1f1',
            }}
          >
          {error && (
            <Box sx={{ mb: 2 }}>
              <Typography color="error">{error}</Typography>
            </Box>
          )}

          {/* Вкладка 0: Основные данные */}
          {activeTab === 0 && (
            <>
              <Typography variant="h6" gutterBottom sx={{ mt: 1 }}>
                Персональные данные
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    required
                    label="Фамилия"
                    value={formData.lastName}
                    onChange={handleChange('lastName')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    required
                    label="Имя"
                    value={formData.firstName}
                    onChange={handleChange('firstName')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Отчество"
                    value={formData.middleName}
                    onChange={handleChange('middleName')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    required
                    label="Дата рождения"
                    type="date"
                    value={formData.dateOfBirth}
                    onChange={handleChange('dateOfBirth')}
                    InputLabelProps={{ shrink: true }}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    required
                    select
                    label="Пол"
                    value={formData.gender}
                    onChange={(e) =>
                      setFormData((prev) => ({ ...prev, gender: Number(e.target.value) }))
                    }
                  >
                    <MenuItem value={0}>Мужской</MenuItem>
                    <MenuItem value={1}>Женский</MenuItem>
                  </TextField>
                </Grid>
              </Grid>

              <Divider sx={{ my: 3 }} />

              <Typography variant="h6" gutterBottom>
                Контактная информация
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Телефон"
                    value={formData.phone}
                    onChange={handleChange('phone')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Email"
                    type="email"
                    value={formData.email}
                    onChange={handleChange('email')}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Адрес (по месту пребывания)"
                    multiline
                    rows={2}
                    value={formData.address}
                    onChange={handleChange('address')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Адрес регистрации"
                    multiline
                    rows={2}
                    value={formData.registeredAddress}
                    onChange={handleChange('registeredAddress')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Фактический адрес проживания"
                    multiline
                    rows={2}
                    value={formData.actualAddress}
                    onChange={handleChange('actualAddress')}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 3 }} />

              <Typography variant="h6" gutterBottom>
                Документы
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="СНИЛС"
                    value={formData.snils}
                    onChange={handleChange('snils')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Полис ОМС"
                    value={formData.medicalPolicy}
                    onChange={handleChange('medicalPolicy')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Серия паспорта"
                    value={formData.passportSeries}
                    onChange={handleChange('passportSeries')}
                  />
                </Grid>
                <Grid item xs={12} sm={8}>
                  <TextField
                    fullWidth
                    label="Номер паспорта"
                    value={formData.passportNumber}
                    onChange={handleChange('passportNumber')}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Кем выдан"
                    value={formData.passportIssuedBy}
                    onChange={handleChange('passportIssuedBy')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Дата выдачи"
                    type="date"
                    value={formData.passportIssueDate}
                    onChange={handleChange('passportIssueDate')}
                    InputLabelProps={{ shrink: true }}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Код подразделения"
                    value={formData.passportSubdivisionCode}
                    onChange={handleChange('passportSubdivisionCode')}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 3 }} />

              <Typography variant="h6" gutterBottom>
                Правовой статус и опека
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    select
                    label="Статус дееспособности"
                    value={formData.legalCapacityStatus}
                    onChange={(e) =>
                      setFormData((prev) => ({ ...prev, legalCapacityStatus: Number(e.target.value) }))
                    }
                  >
                    <MenuItem value={0}>Дееспособный</MenuItem>
                    <MenuItem value={1}>Недееспособный</MenuItem>
                    <MenuItem value={2}>Ограниченно дееспособный</MenuItem>
                  </TextField>
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    select
                    label="Группа инвалидности"
                    value={formData.disabilityGroup ?? ''}
                    onChange={(e) =>
                      setFormData((prev) => ({
                        ...prev,
                        disabilityGroup: e.target.value === '' ? undefined : Number(e.target.value),
                      }))
                    }
                  >
                    <MenuItem value="">Не указана</MenuItem>
                    <MenuItem value={1}>I группа</MenuItem>
                    <MenuItem value={2}>II группа</MenuItem>
                    <MenuItem value={3}>III группа</MenuItem>
                    <MenuItem value={4}>Ребёнок-инвалид</MenuItem>
                  </TextField>
                </Grid>
                {formData.legalCapacityStatus === 1 && (
                  <>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Опекун/попечитель (ФИО)"
                        value={formData.guardianFullName}
                        onChange={handleChange('guardianFullName')}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Родство"
                        value={formData.guardianRelation}
                        onChange={handleChange('guardianRelation')}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Телефон опекуна"
                        value={formData.guardianPhone}
                        onChange={handleChange('guardianPhone')}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6} />
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Серия паспорта опекуна"
                        value={formData.guardianPassportSeries}
                        onChange={handleChange('guardianPassportSeries')}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Номер паспорта опекуна"
                        value={formData.guardianPassportNumber}
                        onChange={handleChange('guardianPassportNumber')}
                      />
                    </Grid>
                    <Grid item xs={12}>
                      <TextField
                        fullWidth
                        label="Основание решения"
                        value={formData.guardianDecisionBasis}
                        onChange={handleChange('guardianDecisionBasis')}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Номер документа"
                        value={formData.guardianDocumentNumber}
                        onChange={handleChange('guardianDocumentNumber')}
                      />
                    </Grid>
                    <Grid item xs={12} sm={6}>
                      <TextField
                        fullWidth
                        label="Дата документа"
                        type="date"
                        value={formData.guardianDocumentDate}
                        onChange={handleChange('guardianDocumentDate')}
                        InputLabelProps={{ shrink: true }}
                      />
                    </Grid>
                  </>
                )}
              </Grid>

              <Divider sx={{ my: 3 }} />

              <Typography variant="h6" gutterBottom>
                Медицинские данные
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Группа крови"
                    select
                    value={formData.bloodType}
                    onChange={handleChange('bloodType')}
                  >
                    <MenuItem value="">Не указана</MenuItem>
                    <MenuItem value="I+">I (O) Rh+</MenuItem>
                    <MenuItem value="I-">I (O) Rh-</MenuItem>
                    <MenuItem value="II+">II (A) Rh+</MenuItem>
                    <MenuItem value="II-">II (A) Rh-</MenuItem>
                    <MenuItem value="III+">III (B) Rh+</MenuItem>
                    <MenuItem value="III-">III (B) Rh-</MenuItem>
                    <MenuItem value="IV+">IV (AB) Rh+</MenuItem>
                    <MenuItem value="IV-">IV (AB) Rh-</MenuItem>
                  </TextField>
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Рост (см)"
                    type="number"
                    value={formData.height}
                    onChange={handleChange('height')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Вес (кг)"
                    type="number"
                    value={formData.weight}
                    onChange={handleChange('weight')}
                  />
                </Grid>
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Анамнез"
                    multiline
                    rows={3}
                    value={formData.medicalHistory}
                    onChange={handleChange('medicalHistory')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Аллергии"
                    multiline
                    rows={2}
                    value={formData.allergies}
                    onChange={handleChange('allergies')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Противопоказания"
                    multiline
                    rows={2}
                    value={formData.contraindications}
                    onChange={handleChange('contraindications')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Хронические заболевания"
                    multiline
                    rows={2}
                    value={formData.chronicDiseases}
                    onChange={handleChange('chronicDiseases')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                    label="Текущие препараты"
                    multiline
                    rows={2}
                    value={formData.currentMedications}
                    onChange={handleChange('currentMedications')}
                  />
                </Grid>
              </Grid>

              <Divider sx={{ my: 3 }} />

              <Typography variant="h6" gutterBottom>
                Экстренный контакт
              </Typography>
              <Grid container spacing={2}>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="ФИО контакта"
                    value={formData.emergencyContactName}
                    onChange={handleChange('emergencyContactName')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Телефон"
                    value={formData.emergencyContactPhone}
                    onChange={handleChange('emergencyContactPhone')}
                  />
                </Grid>
                <Grid item xs={12} sm={4}>
                  <TextField
                    fullWidth
                    label="Родство"
                    value={formData.emergencyContactRelation}
                    onChange={handleChange('emergencyContactRelation')}
                  />
                </Grid>
              </Grid>
            </>
          )}

          {/* Вкладка 1: Расширенные персональные данные */}
          {activeTab === 1 && (
            <>
            <Typography variant="h6" gutterBottom sx={{ mt: 1 }}>
              Социально-демографические данные
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  select
                  label="Социальный статус"
                  value={formData.socialStatus ?? ''}
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      socialStatus: e.target.value === '' ? undefined : Number(e.target.value),
                    }))
                  }
                >
                  <MenuItem value="">Не указан</MenuItem>
                  <MenuItem value={0}>Работающий</MenuItem>
                  <MenuItem value={1}>Пенсионер</MenuItem>
                  <MenuItem value={2}>Безработный</MenuItem>
                  <MenuItem value={3}>Студент</MenuItem>
                  <MenuItem value={4}>Инвалид</MenuItem>
                  <MenuItem value={5}>Домохозяйка</MenuItem>
                </TextField>
              </Grid>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  select
                  label="Уровень образования"
                  value={formData.educationLevel ?? ''}
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      educationLevel: e.target.value === '' ? undefined : Number(e.target.value),
                    }))
                  }
                >
                  <MenuItem value="">Не указан</MenuItem>
                  <MenuItem value={0}>Начальное</MenuItem>
                  <MenuItem value={1}>Среднее (9 классов)</MenuItem>
                  <MenuItem value={2}>Среднее полное (11 классов)</MenuItem>
                  <MenuItem value={3}>Среднее специальное</MenuItem>
                  <MenuItem value={4}>Неоконченное высшее</MenuItem>
                  <MenuItem value={5}>Высшее</MenuItem>
                </TextField>
              </Grid>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  select
                  label="Семейное положение"
                  value={formData.maritalStatus ?? ''}
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      maritalStatus: e.target.value === '' ? undefined : Number(e.target.value),
                    }))
                  }
                >
                  <MenuItem value="">Не указано</MenuItem>
                  <MenuItem value={0}>Холост/Не замужем</MenuItem>
                  <MenuItem value={1}>Женат/Замужем</MenuItem>
                  <MenuItem value={2}>Разведен/Разведена</MenuItem>
                  <MenuItem value={3}>Вдовец/Вдова</MenuItem>
                  <MenuItem value={4}>Гражданский брак</MenuItem>
                </TextField>
              </Grid>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Количество детей"
                  type="number"
                  value={formData.childrenCount}
                  onChange={handleChange('childrenCount')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Профессия/Специальность"
                  value={formData.profession}
                  onChange={handleChange('profession')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Место работы/Учебы"
                  value={formData.workplace}
                  onChange={handleChange('workplace')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Должность"
                  value={formData.workPosition}
                  onChange={handleChange('workPosition')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Трудовой стаж (лет)"
                  type="number"
                  value={formData.workExperienceYears}
                  onChange={handleChange('workExperienceYears')}
                />
              </Grid>
            </Grid>

            <Divider sx={{ my: 3 }} />

            <Typography variant="h6" gutterBottom>
              Расширенная контактная информация
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Дополнительный телефон"
                  value={formData.phoneSecondary}
                  onChange={handleChange('phoneSecondary')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Рабочий телефон"
                  value={formData.phoneWork}
                  onChange={handleChange('phoneWork')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Дополнительный email"
                  type="email"
                  value={formData.emailSecondary}
                  onChange={handleChange('emailSecondary')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="WhatsApp"
                  value={formData.whatsApp}
                  onChange={handleChange('whatsApp')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Telegram"
                  value={formData.telegram}
                  onChange={handleChange('telegram')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Viber"
                  value={formData.viber}
                  onChange={handleChange('viber')}
                />
              </Grid>
            </Grid>

            <Divider sx={{ my: 3 }} />

            <Typography variant="h6" gutterBottom>
              Жилищные условия
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  select
                  label="Тип жилья"
                  value={formData.housingType ?? ''}
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      housingType: e.target.value === '' ? undefined : Number(e.target.value),
                    }))
                  }
                >
                  <MenuItem value="">Не указан</MenuItem>
                  <MenuItem value={0}>Квартира</MenuItem>
                  <MenuItem value={1}>Частный дом</MenuItem>
                  <MenuItem value={2}>Общежитие</MenuItem>
                  <MenuItem value={3}>Интернат</MenuItem>
                  <MenuItem value={4}>Временное жилье</MenuItem>
                </TextField>
              </Grid>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Этаж"
                  type="number"
                  value={formData.floor}
                  onChange={handleChange('floor')}
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={formData.hasElevator ?? false}
                      onChange={(e) =>
                        setFormData((prev) => ({ ...prev, hasElevator: e.target.checked }))
                      }
                    />
                  }
                  label="Наличие лифта"
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={formData.isAccessibleForDisabled ?? false}
                      onChange={(e) =>
                        setFormData((prev) => ({ ...prev, isAccessibleForDisabled: e.target.checked }))
                      }
                    />
                  }
                  label="Доступно для инвалидов"
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Площадь жилья (м²)"
                  type="number"
                  value={formData.housingArea}
                  onChange={handleChange('housingArea')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Количество проживающих"
                  type="number"
                  value={formData.residentsCount}
                  onChange={handleChange('residentsCount')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Расстояние до поликлиники (км)"
                  type="number"
                  value={formData.distanceToClinic}
                  onChange={handleChange('distanceToClinic')}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Условия проживания"
                  multiline
                  rows={2}
                  value={formData.housingConditions}
                  onChange={handleChange('housingConditions')}
                />
              </Grid>
            </Grid>

            <Divider sx={{ my: 3 }} />

            <Typography variant="h6" gutterBottom>
              Социально-экономические данные
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  select
                  label="Уровень дохода"
                  value={formData.incomeLevel ?? ''}
                  onChange={(e) =>
                    setFormData((prev) => ({
                      ...prev,
                      incomeLevel: e.target.value === '' ? undefined : Number(e.target.value),
                    }))
                  }
                >
                  <MenuItem value="">Не указан</MenuItem>
                  <MenuItem value={0}>Ниже прожиточного минимума</MenuItem>
                  <MenuItem value={1}>На уровне прожиточного минимума</MenuItem>
                  <MenuItem value={2}>Выше прожиточного минимума</MenuItem>
                </TextField>
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Источники дохода"
                  multiline
                  rows={2}
                  value={formData.incomeSources}
                  onChange={handleChange('incomeSources')}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Социальные льготы"
                  multiline
                  rows={2}
                  value={formData.socialBenefits}
                  onChange={handleChange('socialBenefits')}
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={formData.hasFreeTreatmentRight ?? false}
                      onChange={(e) =>
                        setFormData((prev) => ({ ...prev, hasFreeTreatmentRight: e.target.checked }))
                      }
                    />
                  }
                  label="Право на бесплатное лечение"
                />
              </Grid>
              <Grid item xs={12} sm={6}>
                <FormControlLabel
                  control={
                    <Checkbox
                      checked={formData.hasPrivateInsurance ?? false}
                      onChange={(e) =>
                        setFormData((prev) => ({ ...prev, hasPrivateInsurance: e.target.checked }))
                      }
                    />
                  }
                  label="Наличие ДМС"
                />
              </Grid>
              {formData.hasFreeTreatmentRight && (
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Основание для бесплатного лечения"
                    value={formData.freeTreatmentBasis}
                    onChange={handleChange('freeTreatmentBasis')}
                  />
                </Grid>
              )}
              {formData.hasPrivateInsurance && (
                <Grid item xs={12}>
                  <TextField
                    fullWidth
                    label="Компания ДМС"
                    value={formData.privateInsuranceCompany}
                    onChange={handleChange('privateInsuranceCompany')}
                  />
                </Grid>
              )}
            </Grid>
            </>
          )}

          {/* Вкладка 2: Медицинские данные */}
          {activeTab === 2 && (
            <>
            <Typography variant="h6" gutterBottom sx={{ mt: 1 }}>
              Расширенные медицинские данные
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Детальные аллергии"
                  multiline
                  rows={3}
                  value={formData.allergiesDetailed}
                  onChange={handleChange('allergiesDetailed')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Пищевые аллергии"
                  multiline
                  rows={2}
                  value={formData.foodAllergies}
                  onChange={handleChange('foodAllergies')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Аллергии на материалы"
                  multiline
                  rows={2}
                  value={formData.materialAllergies}
                  onChange={handleChange('materialAllergies')}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Непереносимость препаратов"
                  multiline
                  rows={2}
                  value={formData.drugIntolerances}
                  onChange={handleChange('drugIntolerances')}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Наследственные заболевания в семье"
                  multiline
                  rows={3}
                  value={formData.familyMedicalHistory}
                  onChange={handleChange('familyMedicalHistory')}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Генетические риски"
                  multiline
                  rows={2}
                  value={formData.geneticRisks}
                  onChange={handleChange('geneticRisks')}
                />
              </Grid>
            </Grid>

            <Divider sx={{ my: 3 }} />

            <Typography variant="h6" gutterBottom>
              Функциональные ограничения
            </Typography>
            <Grid container spacing={2}>
              <Grid item xs={12} sm={6}>
                <TextField
                  fullWidth
                  label="Ограничения передвижения"
                  multiline
                  rows={2}
                  value={formData.mobilityLimitations}
                  onChange={handleChange('mobilityLimitations')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Ограничения самообслуживания"
                  multiline
                  rows={2}
                  value={formData.selfCareLimitations}
                  onChange={handleChange('selfCareLimitations')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Ограничения общения"
                  multiline
                  rows={2}
                  value={formData.communicationLimitations}
                  onChange={handleChange('communicationLimitations')}
                  />
                </Grid>
                <Grid item xs={12} sm={6}>
                  <TextField
                    fullWidth
                  label="Когнитивные нарушения"
                  multiline
                  rows={2}
                  value={formData.cognitiveLimitations}
                  onChange={handleChange('cognitiveLimitations')}
                />
              </Grid>
              <Grid item xs={12}>
                <TextField
                  fullWidth
                  label="Психоэмоциональное состояние"
                  multiline
                  rows={2}
                  value={formData.psychologicalState}
                  onChange={handleChange('psychologicalState')}
                />
              </Grid>
            </Grid>
            </>
          )}
          </Box>
        </DialogContent>
        <DialogActions
          sx={{
            flexShrink: 0,
            borderTop: '1px solid',
            borderColor: 'divider',
            padding: '12px 24px',
            backgroundColor: 'background.paper',
          }}
        >
          <Button onClick={onClose} disabled={loading}>
            Отмена
          </Button>
          <Button type="submit" variant="contained" disabled={loading}>
            {loading ? 'Сохранение...' : 'Сохранить'}
          </Button>
        </DialogActions>
      </form>
    </Dialog>
  )
}

