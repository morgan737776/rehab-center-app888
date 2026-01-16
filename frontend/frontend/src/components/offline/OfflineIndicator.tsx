/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Индикатор офлайн статуса
 */

import React, { useState, useEffect } from 'react'
import { Alert, Snackbar, Chip, Stack, Box, Typography, LinearProgress } from '@mui/material'
import { offlineService } from '@/services/offline.service'
import CloudOffIcon from '@mui/icons-material/CloudOff'
import CloudDoneIcon from '@mui/icons-material/CloudDone'
import SyncIcon from '@mui/icons-material/Sync'
import SyncProblemIcon from '@mui/icons-material/SyncProblem'

export const OfflineIndicator: React.FC = () => {
  const [isOnline, setIsOnline] = useState(offlineService.isOnlineStatus())
  const [syncStats, setSyncStats] = useState<{
    pending: number
    syncing: number
    failed: number
    completed: number
  } | null>(null)
  const [isLoading, setIsLoading] = useState(false)

  useEffect(() => {
    // Подписка на изменения онлайн статуса
    const unsubscribe = offlineService.onStatusChange((online) => {
      setIsOnline(online)
      if (online) {
        // При восстановлении связи обновляем статистику
        updateSyncStats()
      }
    })

    // Загрузка статистики синхронизации
    updateSyncStats()

    // Периодическое обновление статистики
    const interval = setInterval(updateSyncStats, 5000)

    return () => {
      unsubscribe()
      clearInterval(interval)
    }
  }, [])

  const updateSyncStats = async () => {
    try {
      const stats = await offlineService.getSyncStats()
      setSyncStats(stats)
    } catch (error) {
      console.error('Failed to get sync stats:', error)
    }
  }

  const handleSyncNow = async () => {
    setIsLoading(true)
    try {
      await offlineService.fullSync()
      await updateSyncStats()
    } catch (error) {
      console.error('Sync failed:', error)
    } finally {
      setIsLoading(false)
    }
  }

  if (isOnline && (!syncStats || syncStats.pending === 0)) {
    return null // Не показываем индикатор, если онлайн и нет операций в очереди
  }

  return (
    <Box
      sx={{
        position: 'fixed',
        bottom: 16,
        right: 16,
        zIndex: 1300,
        minWidth: 300,
        maxWidth: 400,
      }}
    >
      <Alert
        severity={isOnline ? (syncStats?.failed && syncStats.failed > 0 ? 'warning' : 'info') : 'error'}
        icon={isOnline ? <CloudDoneIcon /> : <CloudOffIcon />}
        action={
          <Stack direction="row" spacing={1} alignItems="center">
            {syncStats && syncStats.pending > 0 && (
              <Chip
                label={`${syncStats.pending} в очереди`}
                size="small"
                color={syncStats.failed > 0 ? 'error' : 'default'}
              />
            )}
            {isOnline && syncStats && syncStats.pending > 0 && (
              <Chip
                icon={<SyncIcon />}
                label="Синхронизировать"
                size="small"
                onClick={handleSyncNow}
                disabled={isLoading}
                sx={{ cursor: 'pointer' }}
              />
            )}
          </Stack>
        }
      >
        <Stack spacing={0.5}>
          <Typography variant="body2" fontWeight="bold">
            {isOnline ? 'Онлайн' : 'Офлайн режим'}
          </Typography>
          {!isOnline && (
            <Typography variant="caption">
              Работаете с локальными данными. Изменения будут синхронизированы при восстановлении связи.
            </Typography>
          )}
          {isOnline && syncStats && (
            <>
              {syncStats.pending > 0 && (
                <Typography variant="caption">
                  {syncStats.pending} операций ожидают синхронизации
                </Typography>
              )}
              {syncStats.failed > 0 && (
                <Typography variant="caption" color="error">
                  {syncStats.failed} операций не удалось синхронизировать
                </Typography>
              )}
            </>
          )}
          {isLoading && <LinearProgress size="small" sx={{ mt: 1 }} />}
        </Stack>
      </Alert>
    </Box>
  )
}

