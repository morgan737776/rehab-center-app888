import React, { useState, useMemo } from 'react'
import { Box, Paper, Typography, Stack, TextField, Button, Alert, Grid, Divider, Chip } from '@mui/material'
import { Calculate as CalculateIcon, Height as HeightIcon, MonitorWeight as WeightIcon, LocalHospital as HospitalIcon } from '@mui/icons-material'

/**
 * Компонент клинических калькуляторов
 * Автоматический расчет: ИМТ, ПДР (дата родов), СКФ (скорость клубочковой фильтрации)
 */

export interface CalculatorResult {
  value: number
  unit: string
  interpretation: string
  severity?: 'normal' | 'warning' | 'danger'
}

interface ClinicalCalculatorsProps {
  onResult?: (calculator: string, result: CalculatorResult) => void
}

/**
 * Компонент для клинических калькуляторов
 */
export const ClinicalCalculators: React.FC<ClinicalCalculatorsProps> = ({
  onResult,
}) => {
  const [bmi, setBmi] = useState({ height: '', weight: '' })
  const [edc, setEdc] = useState({ lmp: '' }) // Expected Date of Confinement (ПДР)
  const [egfr, setEgfr] = useState({
    age: '',
    gender: 'male' as 'male' | 'female',
    creatinine: '',
    race: 'white' as 'white' | 'black',
  })

  // Расчет ИМТ (Индекс массы тела)
  const bmiResult = useMemo<CalculatorResult | null>(() => {
    const height = parseFloat(bmi.height)
    const weight = parseFloat(bmi.weight)

    if (!height || !weight || height <= 0 || weight <= 0) {
      return null
    }

    const heightInMeters = height / 100
    const bmiValue = weight / (heightInMeters * heightInMeters)
    
    let interpretation = ''
    let severity: 'normal' | 'warning' | 'danger' = 'normal'

    if (bmiValue < 18.5) {
      interpretation = 'Недостаточная масса тела'
      severity = 'warning'
    } else if (bmiValue < 25) {
      interpretation = 'Нормальная масса тела'
      severity = 'normal'
    } else if (bmiValue < 30) {
      interpretation = 'Избыточная масса тела'
      severity = 'warning'
    } else if (bmiValue < 35) {
      interpretation = 'Ожирение I степени'
      severity = 'danger'
    } else if (bmiValue < 40) {
      interpretation = 'Ожирение II степени'
      severity = 'danger'
    } else {
      interpretation = 'Ожирение III степени (морбидное)'
      severity = 'danger'
    }

    return {
      value: bmiValue,
      unit: 'кг/м²',
      interpretation,
      severity,
    }
  }, [bmi.height, bmi.weight])

  // Расчет ПДР (Предполагаемая дата родов) по правилу Негеле
  const edcResult = useMemo<{ date: string; interpretation: string } | null>(() => {
    if (!edc.lmp) return null

    const lmpDate = new Date(edc.lmp)
    if (isNaN(lmpDate.getTime())) return null

    // Правило Негеле: ПДР = первый день последней менструации + 280 дней (40 недель)
    const edcDate = new Date(lmpDate)
    edcDate.setDate(edcDate.getDate() + 280)

    const today = new Date()
    const weeksPregnant = Math.floor((today.getTime() - lmpDate.getTime()) / (1000 * 60 * 60 * 24 * 7))
    const daysRemaining = Math.ceil((edcDate.getTime() - today.getTime()) / (1000 * 60 * 60 * 24))

    let interpretation = ''
    if (weeksPregnant < 0) {
      interpretation = 'Срок беременности отрицательный. Проверьте дату последней менструации.'
    } else if (weeksPregnant < 37) {
      interpretation = `Срок беременности: ${weeksPregnant} недель. До родов примерно ${daysRemaining} дней.`
    } else if (weeksPregnant <= 42) {
      interpretation = `Срок беременности: ${weeksPregnant} недель. Роды ожидаются в ближайшее время.`
    } else {
      interpretation = `Срок беременности: ${weeksPregnant} недель. Переношенная беременность.`
    }

    return {
      date: edcDate.toLocaleDateString('ru-RU'),
      interpretation,
    }
  }, [edc.lmp])

  // Расчет СКФ (Скорость клубочковой фильтрации) по формуле CKD-EPI
  const egfrResult = useMemo<CalculatorResult | null>(() => {
    const age = parseFloat(egfr.age)
    const creatinine = parseFloat(egfr.creatinine)

    if (!age || !creatinine || age <= 0 || age > 120 || creatinine <= 0 || creatinine > 10) {
      return null
    }

    const genderFactor = egfr.gender === 'female' ? 0.993 : 1
    const raceFactor = egfr.race === 'black' ? 1.159 : 1

    // Упрощенная формула CKD-EPI (для мужчин, креатинин в мг/дл, возраст в годах)
    // В реальности используется более сложная формула с разными коэффициентами
    // Здесь упрощенная версия: eGFR = 141 * (min(Cr/k, 1)^α) * (max(Cr/k, 1)^-1.209) * 0.993^Age * 1.018 [if female] * 1.159 [if black]
    
    // Упрощенная версия для демонстрации (требуется более точная формула для продакшена)
    const k = egfr.gender === 'female' ? 0.7 : 0.9
    const alpha = egfr.gender === 'female' ? -0.329 : -0.411
    
    // Конвертируем креатинин из мкмоль/л в мг/дл (примерно: мкмоль/л / 88.4 = мг/дл)
    const creatinineMgdl = creatinine / 88.4
    
    const term1 = Math.min(creatinineMgdl / k, 1)
    const term2 = Math.max(creatinineMgdl / k, 1)
    
    const egfrValue = 141 * Math.pow(term1, alpha) * Math.pow(term2, -1.209) * 
                      Math.pow(0.993, age) * (egfr.gender === 'female' ? 1.018 : 1) * 
                      (egfr.race === 'black' ? 1.159 : 1)
    
    let interpretation = ''
    let severity: 'normal' | 'warning' | 'danger' = 'normal'

    if (egfrValue >= 90) {
      interpretation = 'Нормальная функция почек (стадия CKD 1)'
      severity = 'normal'
    } else if (egfrValue >= 60) {
      interpretation = 'Незначительное снижение функции почек (стадия CKD 2)'
      severity = 'warning'
    } else if (egfrValue >= 45) {
      interpretation = 'Умеренное снижение функции почек (стадия CKD 3a)'
      severity = 'warning'
    } else if (egfrValue >= 30) {
      interpretation = 'Умеренно-тяжелое снижение функции почек (стадия CKD 3b)'
      severity = 'danger'
    } else if (egfrValue >= 15) {
      interpretation = 'Тяжелое снижение функции почек (стадия CKD 4)'
      severity = 'danger'
    } else {
      interpretation = 'Терминальная стадия почечной недостаточности (стадия CKD 5)'
      severity = 'danger'
    }

    return {
      value: egfrValue,
      unit: 'мл/мин/1.73м²',
      interpretation,
      severity,
    }
  }, [egfr.age, egfr.gender, egfr.creatinine, egfr.race])

  const getSeverityColor = (severity?: 'normal' | 'warning' | 'danger'): 'success' | 'warning' | 'error' => {
    switch (severity) {
      case 'normal':
        return 'success'
      case 'warning':
        return 'warning'
      case 'danger':
        return 'error'
      default:
        return 'success'
    }
  }

  return (
    <Box>
      <Paper variant="outlined" sx={{ p: 2 }}>
        <Typography variant="h6" gutterBottom>
          Клинические калькуляторы
        </Typography>

        <Stack spacing={3}>
          {/* ИМТ калькулятор */}
          <Box>
            <Typography variant="subtitle1" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <HeightIcon fontSize="small" />
              Индекс массы тела (ИМТ)
            </Typography>
            <Grid container spacing={2} sx={{ mt: 1 }}>
              <Grid item xs={6}>
                <TextField
                  fullWidth
                  label="Рост (см)"
                  type="number"
                  value={bmi.height}
                  onChange={(e) => setBmi({ ...bmi, height: e.target.value })}
                  InputProps={{
                    endAdornment: 'см',
                  }}
                />
              </Grid>
              <Grid item xs={6}>
                <TextField
                  fullWidth
                  label="Вес (кг)"
                  type="number"
                  value={bmi.weight}
                  onChange={(e) => setBmi({ ...bmi, weight: e.target.value })}
                  InputProps={{
                    endAdornment: 'кг',
                  }}
                />
              </Grid>
            </Grid>
            {bmiResult && (
              <Alert 
                severity={getSeverityColor(bmiResult.severity)} 
                sx={{ mt: 2 }}
                icon={<CalculateIcon />}
              >
                <Typography variant="body2">
                  <strong>ИМТ: {bmiResult.value.toFixed(1)} {bmiResult.unit}</strong>
                </Typography>
                <Typography variant="body2">
                  {bmiResult.interpretation}
                </Typography>
              </Alert>
            )}
          </Box>

          <Divider />

          {/* ПДР калькулятор */}
          <Box>
            <Typography variant="subtitle1" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <HospitalIcon fontSize="small" />
              Предполагаемая дата родов (ПДР)
            </Typography>
            <TextField
              fullWidth
              label="Первый день последней менструации"
              type="date"
              value={edc.lmp}
              onChange={(e) => setEdc({ lmp: e.target.value })}
              InputLabelProps={{
                shrink: true,
              }}
              sx={{ mt: 1 }}
            />
            {edcResult && (
              <Alert severity="info" sx={{ mt: 2 }} icon={<CalculateIcon />}>
                <Typography variant="body2">
                  <strong>ПДР: {edcResult.date}</strong>
                </Typography>
                <Typography variant="body2">
                  {edcResult.interpretation}
                </Typography>
              </Alert>
            )}
          </Box>

          <Divider />

          {/* СКФ калькулятор */}
          <Box>
            <Typography variant="subtitle1" gutterBottom sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
              <CalculateIcon fontSize="small" />
              Скорость клубочковой фильтрации (СКФ, eGFR)
            </Typography>
            <Stack spacing={2} sx={{ mt: 1 }}>
              <Grid container spacing={2}>
                <Grid item xs={6}>
                  <TextField
                    fullWidth
                    label="Возраст"
                    type="number"
                    value={egfr.age}
                    onChange={(e) => setEgfr({ ...egfr, age: e.target.value })}
                    InputProps={{
                      endAdornment: 'лет',
                    }}
                  />
                </Grid>
                <Grid item xs={6}>
                  <TextField
                    fullWidth
                    select
                    label="Пол"
                    value={egfr.gender}
                    onChange={(e) => setEgfr({ ...egfr, gender: e.target.value as 'male' | 'female' })}
                    SelectProps={{
                      native: true,
                    }}
                  >
                    <option value="male">Мужской</option>
                    <option value="female">Женский</option>
                  </TextField>
                </Grid>
              </Grid>
              <Grid container spacing={2}>
                <Grid item xs={6}>
                  <TextField
                    fullWidth
                    label="Креатинин сыворотки"
                    type="number"
                    value={egfr.creatinine}
                    onChange={(e) => setEgfr({ ...egfr, creatinine: e.target.value })}
                    InputProps={{
                      endAdornment: 'мкмоль/л',
                    }}
                    helperText="Норма: мужчины 62-106, женщины 44-80"
                  />
                </Grid>
                <Grid item xs={6}>
                  <TextField
                    fullWidth
                    select
                    label="Раса"
                    value={egfr.race}
                    onChange={(e) => setEgfr({ ...egfr, race: e.target.value as 'white' | 'black' })}
                    SelectProps={{
                      native: true,
                    }}
                  >
                    <option value="white">Европеоидная / Другая</option>
                    <option value="black">Негроидная</option>
                  </TextField>
                </Grid>
              </Grid>
            </Stack>
            {egfrResult && (
              <Alert 
                severity={getSeverityColor(egfrResult.severity)} 
                sx={{ mt: 2 }}
                icon={<CalculateIcon />}
              >
                <Typography variant="body2">
                  <strong>СКФ: {egfrResult.value.toFixed(1)} {egfrResult.unit}</strong>
                </Typography>
                <Typography variant="body2">
                  {egfrResult.interpretation}
                </Typography>
              </Alert>
            )}
          </Box>
        </Stack>
      </Paper>
    </Box>
  )
}

