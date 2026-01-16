import React, { useEffect, useState } from 'react'
import { Box, Paper, Typography, Chip, Alert, Button } from '@mui/material'
import { MapView } from './MapView'
import { useSignalR } from '@/hooks/useSignalR'
import LocationOnIcon from '@mui/icons-material/LocationOn'
import RouteIcon from '@mui/icons-material/Route'

interface BrigadeTrackingMapProps {
  brigadeId: string
  brigadeName: string
  height?: string | number
}

interface BrigadeLocation {
  brigadeId: string
  latitude: number
  longitude: number
  status?: string
  timestamp: string
}

/**
 * Компонент для отслеживания бригады в реальном времени через SignalR
 */
export const BrigadeTrackingMap: React.FC<BrigadeTrackingMapProps> = ({
  brigadeId,
  brigadeName,
  height = 500,
}) => {
  const { connection: staffStatusConnection } = useSignalR()
  const [currentLocation, setCurrentLocation] = useState<BrigadeLocation | null>(null)
  const [routeHistory, setRouteHistory] = useState<Array<{ lat: number; lon: number }>>([])
  const [isTracking, setIsTracking] = useState(false)

  useEffect(() => {
    if (!staffStatusConnection) return

    const subscribeToBrigade = async () => {
      try {
        // Подписываемся на группу конкретной бригады
        await staffStatusConnection.invoke('JoinGroup', `brigade-${brigadeId}`)
        await staffStatusConnection.invoke('JoinGroup', 'brigades-tracking')
        setIsTracking(true)
      } catch (error) {
        console.error('Ошибка подписки на группу:', error)
      }
    }

    subscribeToBrigade()

    // Обработчик обновления местоположения
    const handleLocationUpdate = (data: BrigadeLocation) => {
      if (data.brigadeId === brigadeId) {
        setCurrentLocation(data)

        // Добавляем точку в историю маршрута
        setRouteHistory((prev) => {
          const newHistory = [...prev, { lat: data.latitude, lon: data.longitude }]
          // Ограничиваем историю последними 100 точками
          return newHistory.slice(-100)
        })
      }
    }

    staffStatusConnection.on('BrigadeLocationUpdated', handleLocationUpdate)

    return () => {
      staffStatusConnection.off('BrigadeLocationUpdated', handleLocationUpdate)
      staffStatusConnection.invoke('LeaveGroup', `brigade-${brigadeId}`).catch(console.error)
      staffStatusConnection.invoke('LeaveGroup', 'brigades-tracking').catch(console.error)
    }
  }, [staffStatusConnection, brigadeId])

  const markers = currentLocation
    ? [
        {
          id: brigadeId,
          lat: currentLocation.latitude,
          lon: currentLocation.longitude,
          label: brigadeName,
          color: 'primary' as const,
        },
      ]
    : []

  const routePoints = routeHistory.length > 1
    ? routeHistory.map((point) => ({ lat: point.lat, lon: point.lon }))
    : undefined

  return (
    <Paper sx={{ p: 2 }}>
      <Box sx={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', mb: 2 }}>
        <Typography variant="h6">
          Трекинг бригады: {brigadeName}
        </Typography>
        <Box sx={{ display: 'flex', gap: 1, alignItems: 'center' }}>
          <Chip
            label={isTracking ? 'Отслеживается' : 'Не отслеживается'}
            color={isTracking ? 'success' : 'default'}
            size="small"
            icon={<LocationOnIcon />}
          />
          {currentLocation && (
            <Chip
              label={`${routeHistory.length} точек`}
              size="small"
              icon={<RouteIcon />}
            />
          )}
        </Box>
      </Box>

      {!currentLocation && (
        <Alert severity="info" sx={{ mb: 2 }}>
          Ожидание обновления местоположения от бригады...
        </Alert>
      )}

      {currentLocation && (
        <Box sx={{ mb: 2 }}>
          <Typography variant="body2" color="text.secondary">
            Последнее обновление:{' '}
            {new Date(currentLocation.timestamp).toLocaleString('ru-RU')}
          </Typography>
          <Typography variant="body2" color="text.secondary">
            Координаты: {currentLocation.latitude.toFixed(6)}, {currentLocation.longitude.toFixed(6)}
          </Typography>
          {currentLocation.status && (
            <Typography variant="body2" color="text.secondary">
              Статус: {currentLocation.status}
            </Typography>
          )}
        </Box>
      )}

      <MapView
        center={
          currentLocation
            ? { lat: currentLocation.latitude, lon: currentLocation.longitude }
            : { lat: 55.7558, lon: 37.6173 } // Москва по умолчанию
        }
        zoom={currentLocation ? 15 : 10}
        markers={markers}
        route={routePoints}
        height={height}
        showControls={false}
      />
    </Paper>
  )
}






