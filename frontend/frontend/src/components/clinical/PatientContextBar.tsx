import React, { useState } from 'react'
import {
  Paper,
  Box,
  Typography,
  Chip,
  Stack,
  Divider,
  alpha,
  useTheme,
  Skeleton,
  Collapse,
  IconButton,
  Tooltip,
  Alert,
} from '@mui/material'
import LocalHospitalIcon from '@mui/icons-material/LocalHospital'
import BloodtypeIcon from '@mui/icons-material/Bloodtype'
import WarningIcon from '@mui/icons-material/Warning'
import InfoIcon from '@mui/icons-material/Info'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'
import ExpandLessIcon from '@mui/icons-material/ExpandLess'
import MedicationIcon from '@mui/icons-material/Medication'
import FavoriteIcon from '@mui/icons-material/Favorite'
import MonitorHeartIcon from '@mui/icons-material/MonitorHeart'
import ScienceIcon from '@mui/icons-material/Science'
import AssignmentIcon from '@mui/icons-material/Assignment'
import { useQuery } from '@tanstack/react-query'
import { patientContextService } from '@/services/clinical/patientContext.service'
import { format, parseISO } from 'date-fns'
import { ru } from 'date-fns/locale'
import type { PatientClinicalContextDto } from '@/types/clinical.types'

interface PatientContextBarProps {
  patientId: string
}

export const PatientContextBar: React.FC<PatientContextBarProps> = ({ patientId }) => {
  const theme = useTheme()
  const [expanded, setExpanded] = useState(false)

  const { data: context, isLoading, error } = useQuery({
    queryKey: ['patient-clinical-context', patientId],
    queryFn: () => patientContextService.getClinicalContext(patientId),
    enabled: !!patientId,
    refetchInterval: 60000, // Обновлять каждую минуту
  })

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

  const formatDateTime = (dateString?: string) => {
    if (!dateString) return null
    try {
      return format(parseISO(dateString), 'dd.MM.yyyy HH:mm', { locale: ru })
    } catch {
      try {
        return format(new Date(dateString), 'dd.MM.yyyy HH:mm', { locale: ru })
      } catch {
        return null
      }
    }
  }

  // Определение цвета для витальных показателей
  const getVitalColor = (value: number | undefined, normalRange: { min: number; max: number }): 'success' | 'warning' | 'error' => {
    if (!value) return 'success'
    if (value < normalRange.min || value > normalRange.max) return 'error'
    if (value < normalRange.min * 1.1 || value > normalRange.max * 0.9) return 'warning'
    return 'success'
  }

  // Парсинг значения витального показателя
  const parseVitalValue = (observation?: { value: string }): number | undefined => {
    if (!observation?.value) return undefined
    try {
      const parsed = JSON.parse(observation.value)
      return typeof parsed === 'number' ? parsed : parsed?.value
    } catch {
      return undefined
    }
  }

  if (isLoading) {
    return (
      <Paper
        elevation={2}
        sx={{
          position: 'sticky',
          top: 64, // Под основной навигацией
          zIndex: 1000,
          p: 2,
          mb: 2,
          borderRadius: 2,
        }}
      >
        <Stack direction="row" spacing={2} alignItems="center">
          <Skeleton variant="text" width={200} />
          <Skeleton variant="rectangular" width={100} height={32} />
          <Skeleton variant="rectangular" width={100} height={32} />
        </Stack>
      </Paper>
    )
  }

  if (error || !context) {
    return null
  }

  const hasAllergies = context.allergies.length > 0
  const hasDrugIntolerances = context.drugIntolerances.length > 0
  const hasCriticalWarnings = context.criticalWarnings.length > 0
  const hasActiveMedications = context.activeMedications.length > 0
  const hasVitals = context.latestBloodPressure || context.latestHeartRate || context.latestTemperature
  const hasLabResults = context.latestLabResults.length > 0
  const hasActiveOrders = context.activeOrders.length > 0

  const bpSys = parseVitalValue(context.latestBloodPressure)
  const bpDia = parseVitalValue(context.latestBloodPressure)
  const heartRate = parseVitalValue(context.latestHeartRate)
  const temperature = parseVitalValue(context.latestTemperature)

  // Определение цвета для АД
  const bpColor = bpSys && bpDia
    ? bpSys > 140 || bpDia > 90
      ? 'error'
      : bpSys > 130 || bpDia > 85
      ? 'warning'
      : 'success'
    : 'default'

  // Определение цвета для пульса
  const hrColor = heartRate
    ? heartRate > 100 || heartRate < 60
      ? 'error'
      : heartRate > 90 || heartRate < 70
      ? 'warning'
      : 'success'
    : 'default'

  // Определение цвета для температуры
  const tempColor = temperature
    ? temperature > 37.5 || temperature < 36.0
      ? 'error'
      : temperature > 37.0 || temperature < 36.5
      ? 'warning'
      : 'success'
    : 'default'

  return (
    <Paper
      elevation={2}
      sx={{
        position: 'sticky',
        top: 64, // Под основной навигацией
        zIndex: 1000,
        p: 1.5,
        mb: 2,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.info.main, 0.05)} 0%, ${alpha(
          theme.palette.background.paper,
          1
        )} 100%)`,
        border: `1px solid ${alpha(theme.palette.info.main, 0.2)}`,
      }}
    >
      <Stack spacing={1}>
        {/* Компактная строка (всегда видна) */}
        <Stack direction="row" spacing={1.5} alignItems="center" flexWrap="wrap" sx={{ minHeight: 40 }}>
          {/* Имя пациента и возраст */}
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 0.5 }}>
            <InfoIcon fontSize="small" color="action" />
            <Typography variant="body2" fontWeight={600}>
              {context.fullName}
            </Typography>
            <Typography variant="body2" color="text.secondary">
              ({context.age} лет, {context.gender === 1 ? 'М' : context.gender === 2 ? 'Ж' : '?'})
            </Typography>
          </Box>

          <Divider orientation="vertical" flexItem />

          {/* Группа крови */}
          {context.bloodType && (
            <>
              <Tooltip title="Группа крови">
                <Chip
                  icon={<BloodtypeIcon />}
                  label={context.bloodType}
                  size="small"
                  color="error"
                  variant="outlined"
                  sx={{ fontWeight: 600 }}
                />
              </Tooltip>
              <Divider orientation="vertical" flexItem />
            </>
          )}

          {/* Аллергии - красная плашка */}
          {hasAllergies && (
            <>
              <Tooltip
                title={
                  <Box>
                    <Typography variant="caption" fontWeight={600} display="block" mb={0.5}>
                      Аллергии:
                    </Typography>
                    {context.allergies.map((allergy, idx) => (
                      <Typography key={idx} variant="caption" display="block">
                        • {allergy}
                      </Typography>
                    ))}
                  </Box>
                }
                arrow
              >
                <Chip
                  icon={<WarningIcon />}
                  label={`Аллергии! (${context.allergies.length})`}
                  size="small"
                  color="error"
                  sx={{ fontWeight: 600 }}
                />
              </Tooltip>
              <Divider orientation="vertical" flexItem />
            </>
          )}

          {/* Непереносимость лекарств */}
          {hasDrugIntolerances && (
            <>
              <Tooltip
                title={
                  <Box>
                    <Typography variant="caption" fontWeight={600} display="block" mb={0.5}>
                      Непереносимость лекарств:
                    </Typography>
                    {context.drugIntolerances.map((intolerance, idx) => (
                      <Typography key={idx} variant="caption" display="block">
                        • {intolerance}
                      </Typography>
                    ))}
                  </Box>
                }
                arrow
              >
                <Chip
                  icon={<WarningIcon />}
                  label="Непереносимость!"
                  size="small"
                  color="warning"
                  sx={{ fontWeight: 600 }}
                />
              </Tooltip>
              <Divider orientation="vertical" flexItem />
            </>
          )}

          {/* Витальные показатели */}
          {bpSys && bpDia && (
            <>
              <Tooltip title={`АД: ${bpSys}/${bpDia} mmHg`} arrow>
                <Chip
                  icon={<MonitorHeartIcon />}
                  label={`АД: ${bpSys}/${bpDia}`}
                  size="small"
                  color={bpColor}
                  variant="outlined"
                />
              </Tooltip>
            </>
          )}

          {heartRate && (
            <>
              <Divider orientation="vertical" flexItem />
              <Tooltip title={`Пульс: ${heartRate} уд/мин`} arrow>
                <Chip
                  icon={<FavoriteIcon />}
                  label={`Пульс: ${heartRate}`}
                  size="small"
                  color={hrColor}
                  variant="outlined"
                />
              </Tooltip>
            </>
          )}

          {temperature && (
            <>
              <Divider orientation="vertical" flexItem />
              <Tooltip title={`Температура: ${temperature}°C`} arrow>
                <Chip
                  icon={<MonitorHeartIcon />}
                  label={`T: ${temperature}°`}
                  size="small"
                  color={tempColor}
                  variant="outlined"
                />
              </Tooltip>
            </>
          )}

          {/* Критические предупреждения */}
          {hasCriticalWarnings && (
            <>
              <Divider orientation="vertical" flexItem />
              <Tooltip
                title={
                  <Box>
                    {context.criticalWarnings.map((warning, idx) => (
                      <Typography key={idx} variant="caption" display="block">
                        ⚠ {warning}
                      </Typography>
                    ))}
                  </Box>
                }
                arrow
              >
                <Chip
                  icon={<WarningIcon />}
                  label={`Внимание! (${context.criticalWarnings.length})`}
                  size="small"
                  color="error"
                  sx={{ fontWeight: 600 }}
                />
              </Tooltip>
            </>
          )}

          {/* Кнопка разворачивания */}
          {(hasActiveMedications || hasLabResults || hasActiveOrders || context.chronicDiagnoses.length > 0) && (
            <>
              <Box sx={{ flexGrow: 1 }} />
              <IconButton
                size="small"
                onClick={() => setExpanded(!expanded)}
                sx={{ ml: 'auto' }}
              >
                {expanded ? <ExpandLessIcon /> : <ExpandMoreIcon />}
              </IconButton>
            </>
          )}
        </Stack>

        {/* Развернутая секция с деталями */}
        <Collapse in={expanded}>
          <Box sx={{ pt: 1, borderTop: `1px solid ${alpha(theme.palette.divider, 0.1)}` }}>
            <Stack spacing={2}>
              {/* Хронические диагнозы */}
              {context.chronicDiagnoses.length > 0 && (
                <Box>
                  <Typography variant="caption" color="text.secondary" fontWeight={600} display="block" mb={0.5}>
                    Хронические заболевания:
                  </Typography>
                  <Stack direction="row" spacing={0.5} flexWrap="wrap">
                    {context.chronicDiagnoses.map((diagnosis, idx) => (
                      <Chip
                        key={idx}
                        label={diagnosis}
                        size="small"
                        variant="outlined"
                        color="default"
                      />
                    ))}
                  </Stack>
                </Box>
              )}

              {/* Активные медикаменты */}
              {hasActiveMedications && (
                <Box>
                  <Typography variant="caption" color="text.secondary" fontWeight={600} display="block" mb={0.5}>
                    Активные медикаменты ({context.activeMedications.length}):
                  </Typography>
                  <Stack direction="row" spacing={0.5} flexWrap="wrap">
                    {context.activeMedications.slice(0, 5).map((med) => (
                      <Tooltip
                        key={med.id}
                        title={`${med.name}${med.dosage ? `, ${med.dosage}` : ''}${med.frequency ? `, ${med.frequency}` : ''}`}
                        arrow
                      >
                        <Chip
                          icon={<MedicationIcon />}
                          label={med.name}
                          size="small"
                          variant="outlined"
                          color="primary"
                        />
                      </Tooltip>
                    ))}
                    {context.activeMedications.length > 5 && (
                      <Chip
                        label={`+${context.activeMedications.length - 5}`}
                        size="small"
                        variant="outlined"
                      />
                    )}
                  </Stack>
                </Box>
              )}

              {/* Последние лабораторные результаты */}
              {hasLabResults && (
                <Box>
                  <Typography variant="caption" color="text.secondary" fontWeight={600} display="block" mb={0.5}>
                    Последние анализы (за 7 дней):
                  </Typography>
                  <Stack direction="row" spacing={0.5} flexWrap="wrap">
                    {context.latestLabResults.slice(0, 5).map((lab) => (
                      <Tooltip
                        key={lab.id}
                        title={`${lab.displayName || lab.code}: ${lab.value}${lab.interpretation ? ` (${lab.interpretation})` : ''}${lab.effectiveDateTime ? ` - ${formatDateTime(lab.effectiveDateTime)}` : ''}`}
                        arrow
                      >
                        <Chip
                          icon={<ScienceIcon />}
                          label={lab.displayName || lab.code}
                          size="small"
                          variant="outlined"
                          color={lab.interpretation === 'high' || lab.interpretation === 'low' || lab.interpretation === 'critical' ? 'warning' : 'default'}
                        />
                      </Tooltip>
                    ))}
                  </Stack>
                </Box>
              )}

              {/* Активные назначения */}
              {hasActiveOrders && (
                <Box>
                  <Typography variant="caption" color="text.secondary" fontWeight={600} display="block" mb={0.5}>
                    Активные назначения ({context.activeOrders.length}):
                  </Typography>
                  <Stack direction="row" spacing={0.5} flexWrap="wrap">
                    {context.activeOrders.slice(0, 5).map((order) => (
                      <Tooltip
                        key={order.id}
                        title={`${order.type === 1 ? 'Лекарство' : order.type === 2 ? 'Анализ' : 'Процедура'}: ${order.drugName || order.serviceName || order.labTestName || 'Назначение'}`}
                        arrow
                      >
                        <Chip
                          icon={<AssignmentIcon />}
                          label={order.drugName || order.serviceName || order.labTestName || 'Назначение'}
                          size="small"
                          variant="outlined"
                          color="info"
                        />
                      </Tooltip>
                    ))}
                    {context.activeOrders.length > 5 && (
                      <Chip
                        label={`+${context.activeOrders.length - 5}`}
                        size="small"
                        variant="outlined"
                      />
                    )}
                  </Stack>
                </Box>
              )}
            </Stack>
          </Box>
        </Collapse>
      </Stack>
    </Paper>
  )
}

