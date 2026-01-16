import React, { useState, useEffect } from 'react'
import { useParams, useNavigate } from 'react-router-dom'
import {
  Box,
  Typography,
  Paper,
  Button,
  TextField,
  Grid,
  Alert,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Divider,
  Card,
  CardContent,
  Chip,
} from '@mui/material'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { visitReportsService, CreateVisitReportDto } from '@/services/visitReports.service'
import { mobileVisitsService } from '@/services/mobileVisits.service'
import { SignatureCanvas } from '@/components/mobile-rehab/SignatureCanvas'
import { MediaUploader, MediaFile } from '@/components/mobile-rehab/MediaUploader'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import SaveIcon from '@mui/icons-material/Save'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import CloudSyncIcon from '@mui/icons-material/CloudSync'

const VisitReportPage = () => {
  const { visitId } = useParams<{ visitId: string }>()
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const [reportText, setReportText] = useState('')
  const [recommendations, setRecommendations] = useState('')
  const [staffSignature, setStaffSignature] = useState('')
  const [patientSignature, setPatientSignature] = useState('')
  const [mediaFiles, setMediaFiles] = useState<MediaFile[]>([])
  const [syncDialogOpen, setSyncDialogOpen] = useState(false)

  const { data: visit, isLoading: visitLoading } = useQuery({
    queryKey: ['mobile-visits', visitId],
    queryFn: () => mobileVisitsService.getById(visitId!),
    enabled: !!visitId,
  })

  const { data: report, isLoading: reportLoading } = useQuery({
    queryKey: ['visit-reports', visitId],
    queryFn: () => visitReportsService.getByVisit(visitId!),
    enabled: !!visitId,
    retry: false, // Не повторять запрос если отчета нет
  })

  useEffect(() => {
    if (report) {
      setReportText(report.reportText || '')
      setRecommendations(report.recommendations || '')
      // Загрузка медиа файлов если есть
      if (report.mediaFiles) {
        // Преобразуем в формат MediaFile для MediaUploader
        // В реальном приложении нужно будет загружать файлы с сервера
      }
    }
  }, [report])

  const handleSave = async () => {
    if (!visitId) return

    try {
      const data: CreateVisitReportDto = {
        reportText,
        recommendations: recommendations || undefined,
        dataProtectionCompliant: true,
        consentDate: new Date().toISOString(),
      }

      if (report) {
        await visitReportsService.update(report.id, data)
      } else {
        await visitReportsService.create(visitId, data)
      }

      // Сохранение подписей
      if (report) {
        if (staffSignature && !report.hasStaffSignature) {
          await visitReportsService.addStaffSignature(report.id, staffSignature)
        }
        if (patientSignature && !report.hasPatientSignature) {
          await visitReportsService.addPatientSignature(report.id, patientSignature)
        }
      }

      queryClient.invalidateQueries({ queryKey: ['visit-reports', visitId] })
      queryClient.invalidateQueries({ queryKey: ['mobile-visits', visitId] })
    } catch (error) {
      console.error('Ошибка сохранения отчета:', error)
      alert('Ошибка сохранения отчета')
    }
  }

  const handleMediaUpload = async (file: MediaFile) => {
    if (!visitId) return

    try {
      await visitReportsService.uploadMedia(visitId, file.file, file.file.name)
      queryClient.invalidateQueries({ queryKey: ['visit-reports', visitId] })
    } catch (error) {
      console.error('Ошибка загрузки медиа:', error)
      alert('Ошибка загрузки файла')
    }
  }

  const handleSyncToEMK = async () => {
    if (!report) return

    try {
      await visitReportsService.syncToEMK(report.id)
      queryClient.invalidateQueries({ queryKey: ['visit-reports', visitId] })
      setSyncDialogOpen(false)
      alert('Отчет синхронизирован с ЭМК')
    } catch (error) {
      console.error('Ошибка синхронизации с ЭМК:', error)
      alert('Ошибка синхронизации с ЭМК')
    }
  }

  if (visitLoading || reportLoading) {
    return <LoadingSpinner />
  }

  if (!visit) {
    return (
      <Alert severity="error" sx={{ m: 2 }}>
        Визит не найден
      </Alert>
    )
  }

  return (
    <Box>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 3 }}>
        <Typography variant="h4">Отчет о визите</Typography>
        <Box sx={{ display: 'flex', gap: 2 }}>
          <Button
            variant="outlined"
            onClick={() => navigate('/mobile-visits')}
          >
            Назад к визитам
          </Button>
          <Button
            variant="contained"
            startIcon={<SaveIcon />}
            onClick={handleSave}
          >
            Сохранить отчет
          </Button>
        </Box>
      </Box>

      {/* Информация о визите */}
      <Paper sx={{ p: 2, mb: 3 }}>
        <Grid container spacing={2}>
          <Grid item xs={12} sm={6}>
            <Typography variant="subtitle2" color="text.secondary">
              Пациент
            </Typography>
            <Typography variant="body1">{visit.patientName}</Typography>
          </Grid>
          <Grid item xs={12} sm={6}>
            <Typography variant="subtitle2" color="text.secondary">
              Бригада
            </Typography>
            <Typography variant="body1">{visit.mobileBrigadeName}</Typography>
          </Grid>
          <Grid item xs={12} sm={6}>
            <Typography variant="subtitle2" color="text.secondary">
              Дата визита
            </Typography>
            <Typography variant="body1">
              {new Date(visit.scheduledDateTime).toLocaleString('ru-RU')}
            </Typography>
          </Grid>
          <Grid item xs={12} sm={6}>
            <Typography variant="subtitle2" color="text.secondary">
              Адрес
            </Typography>
            <Typography variant="body1">{visit.address}</Typography>
          </Grid>
          {report && (
            <Grid item xs={12}>
              <Divider sx={{ my: 1 }} />
              <Box sx={{ display: 'flex', gap: 1, flexWrap: 'wrap' }}>
                <Chip
                  label={report.hasStaffSignature ? 'Подпись сотрудника' : 'Нет подписи сотрудника'}
                  color={report.hasStaffSignature ? 'success' : 'default'}
                  size="small"
                />
                <Chip
                  label={report.hasPatientSignature ? 'Подпись пациента' : 'Нет подписи пациента'}
                  color={report.hasPatientSignature ? 'success' : 'default'}
                  size="small"
                />
                <Chip
                  label={report.syncedToEMK ? 'Синхронизировано с ЭМК' : 'Не синхронизировано'}
                  color={report.syncedToEMK ? 'success' : 'warning'}
                  size="small"
                  icon={report.syncedToEMK ? <CheckCircleIcon /> : <CloudSyncIcon />}
                />
              </Box>
            </Grid>
          )}
        </Grid>
      </Paper>

      {/* Форма отчета */}
      <Paper sx={{ p: 3, mb: 3 }}>
        <Typography variant="h6" gutterBottom>
          Текст отчета
        </Typography>
        <TextField
          fullWidth
          multiline
          rows={8}
          value={reportText}
          onChange={(e) => setReportText(e.target.value)}
          placeholder="Введите текст отчета о визите..."
          sx={{ mb: 3 }}
        />

        <Typography variant="h6" gutterBottom>
          Рекомендации
        </Typography>
        <TextField
          fullWidth
          multiline
          rows={4}
          value={recommendations}
          onChange={(e) => setRecommendations(e.target.value)}
          placeholder="Введите рекомендации..."
          sx={{ mb: 3 }}
        />
      </Paper>

      {/* Медиа файлы */}
      <Paper sx={{ p: 3, mb: 3 }}>
        <Typography variant="h6" gutterBottom>
          Медиа файлы
        </Typography>
        <MediaUploader
          onFilesChange={(files) => {
            setMediaFiles(files)
            // Загружаем новые файлы
            files
              .filter((f) => !f.uploaded)
              .forEach((file) => handleMediaUpload(file))
          }}
          value={mediaFiles}
          maxFiles={20}
          description="Загрузите фото, видео или документы связанные с визитом"
        />
      </Paper>

      {/* Подписи */}
      <Grid container spacing={3} sx={{ mb: 3 }}>
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" gutterBottom>
              Подпись сотрудника
            </Typography>
            <SignatureCanvas
              width={500}
              height={200}
              value={report?.hasStaffSignature ? staffSignature : undefined}
              onSignatureChange={setStaffSignature}
              label="Подпись сотрудника"
              required
            />
          </Paper>
        </Grid>
        <Grid item xs={12} md={6}>
          <Paper sx={{ p: 3 }}>
            <Typography variant="h6" gutterBottom>
              Подпись пациента
            </Typography>
            <SignatureCanvas
              width={500}
              height={200}
              value={report?.hasPatientSignature ? patientSignature : undefined}
              onSignatureChange={setPatientSignature}
              label="Подпись пациента"
              required
            />
          </Paper>
        </Grid>
      </Grid>

      {/* Кнопки действий */}
      <Box sx={{ display: 'flex', gap: 2, justifyContent: 'flex-end', mb: 3 }}>
        {report && (
          <Button
            variant="outlined"
            startIcon={<CloudSyncIcon />}
            onClick={() => setSyncDialogOpen(true)}
            disabled={report.syncedToEMK}
          >
            Синхронизировать с ЭМК
          </Button>
        )}
        <Button
          variant="contained"
          startIcon={<SaveIcon />}
          onClick={handleSave}
          size="large"
        >
          Сохранить отчет
        </Button>
      </Box>

      {/* Диалог синхронизации с ЭМК */}
      <Dialog open={syncDialogOpen} onClose={() => setSyncDialogOpen(false)}>
        <DialogTitle>Синхронизация с ЭМК</DialogTitle>
        <DialogContent>
          <Alert severity="info" sx={{ mb: 2 }}>
            Отчет будет отправлен в ЕГИСЗ для обновления электронной медицинской карты пациента.
          </Alert>
          <Typography>
            Вы уверены, что хотите синхронизировать отчет с ЭМК?
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setSyncDialogOpen(false)}>Отмена</Button>
          <Button variant="contained" onClick={handleSyncToEMK}>
            Синхронизировать
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default VisitReportPage






