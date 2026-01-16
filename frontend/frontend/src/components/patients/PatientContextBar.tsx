import React from 'react'
import {
  Paper,
  Box,
  Typography,
  Chip,
  Stack,
  Divider,
  alpha,
  useTheme,
} from '@mui/material'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import BloodtypeIcon from '@mui/icons-material/Bloodtype'
import WarningIcon from '@mui/icons-material/Warning'
import InfoIcon from '@mui/icons-material/Info'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'

interface PatientContextBarProps {
  patient: {
    id: string
    lastName: string
    firstName: string
    middleName?: string
    birthDate?: string
    bloodGroup?: string
    allergies?: string[]
    primaryDiagnosis?: string
  }
}

export const PatientContextBar: React.FC<PatientContextBarProps> = ({ patient }) => {
  const theme = useTheme()

  const formatDate = (dateString?: string) => {
    if (!dateString) return null
    try {
      return format(parseISO(dateString), 'dd.MM.yyyy', { locale: ru })
    } catch {
      try {
        return format(new Date(dateString), 'dd.MM.yyyy', { locale: ru })
      } catch {
        return null
      }
    }
  }

  const calculateAge = (birthDate?: string) => {
    if (!birthDate) return null
    try {
      const birth = parseISO(birthDate)
      const today = new Date()
      let age = today.getFullYear() - birth.getFullYear()
      const monthDiff = today.getMonth() - birth.getMonth()
      if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birth.getDate())) {
        age--
      }
      return age
    } catch {
      try {
        const birth = new Date(birthDate)
        const today = new Date()
        let age = today.getFullYear() - birth.getFullYear()
        const monthDiff = today.getMonth() - birth.getMonth()
        if (monthDiff < 0 || (monthDiff === 0 && today.getDate() < birth.getDate())) {
          age--
        }
        return age
      } catch {
        return null
      }
    }
  }

  const hasImportantInfo = patient.bloodGroup || patient.allergies?.length || patient.primaryDiagnosis

  if (!hasImportantInfo) {
    return null
  }

  return (
    <Paper
      elevation={2}
      sx={{
        p: 2,
        mb: 3,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
        border: `1px solid ${alpha(theme.palette.info.main, 0.2)}`,
      }}
    >
      <Stack direction="row" spacing={2} alignItems="center" flexWrap="wrap">
        {/* Дата рождения и возраст */}
        {patient.birthDate && (
          <>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <InfoIcon fontSize="small" color="action" />
              <Typography variant="body2" color="text.secondary">
                Дата рождения:
              </Typography>
              <Typography variant="body2" fontWeight={500}>
                {formatDate(patient.birthDate)}
                {calculateAge(patient.birthDate) !== null && ` (${calculateAge(patient.birthDate)} лет)`}
              </Typography>
            </Box>
            <Divider orientation="vertical" flexItem />
          </>
        )}

        {/* Группа крови */}
        {patient.bloodGroup && (
          <>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <BloodtypeIcon fontSize="small" color="error" />
              <Typography variant="body2" color="text.secondary">
                Группа крови:
              </Typography>
              <Chip
                label={patient.bloodGroup}
                size="small"
                color="error"
                variant="outlined"
                sx={{ fontWeight: 600 }}
              />
            </Box>
            <Divider orientation="vertical" flexItem />
          </>
        )}

        {/* Аллергии */}
        {patient.allergies && patient.allergies.length > 0 && (
          <>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
              <WarningIcon fontSize="small" color="warning" />
              <Typography variant="body2" color="text.secondary">
                Аллергии:
              </Typography>
              <Stack direction="row" spacing={0.5} flexWrap="wrap">
                {patient.allergies.map((allergy, index) => (
                  <Chip
                    key={index}
                    label={allergy}
                    size="small"
                    color="warning"
                    icon={<WarningIcon />}
                    sx={{ fontWeight: 500 }}
                  />
                ))}
              </Stack>
            </Box>
            <Divider orientation="vertical" flexItem />
          </>
        )}

        {/* Основной диагноз */}
        {patient.primaryDiagnosis && (
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, flex: 1, minWidth: 200 }}>
            <LocalHospitalIcon fontSize="small" color="primary" />
            <Typography variant="body2" color="text.secondary">
              Основной диагноз:
            </Typography>
            <Typography
              variant="body2"
              fontWeight={500}
              sx={{
                color: 'primary.main',
                overflow: 'hidden',
                textOverflow: 'ellipsis',
                whiteSpace: 'nowrap',
              }}
              title={patient.primaryDiagnosis}
            >
              {patient.primaryDiagnosis}
            </Typography>
          </Box>
        )}
      </Stack>
    </Paper>
  )
}

