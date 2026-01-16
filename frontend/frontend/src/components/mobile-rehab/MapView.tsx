import React, { useEffect, useRef, useState } from 'react'
import { Box, Paper, Typography, Button, Chip, Alert } from '@mui/material'
import LocationOnIcon from '@mui/icons-material/LocationOn'
import RouteIcon from '@mui/icons-material/Route'
import { RoutePoint } from '@/services/maps.service'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
import { MapContainer, TileLayer, Marker, Popup, Polyline, useMap } from 'react-leaflet'

// Инициализация иконок Leaflet
import icon from 'leaflet/dist/images/marker-icon.png'
import iconShadow from 'leaflet/dist/images/marker-shadow.png'

const DefaultIcon = L.icon({
  iconUrl: icon,
  shadowUrl: iconShadow,
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  popupAnchor: [1, -34],
  tooltipAnchor: [16, -28],
  shadowSize: [41, 41],
})

L.Marker.prototype.options.icon = DefaultIcon

interface MapViewProps {
  center: { lat: number; lon: number }
  zoom?: number
  markers?: Array<{
    id: string
    lat: number
    lon: number
    label?: string
    color?: 'primary' | 'secondary' | 'success' | 'warning' | 'error'
  }>
  route?: RoutePoint[]
  showControls?: boolean
  height?: string | number
  onMarkerClick?: (markerId: string) => void
}

// Компонент для автоматического центрирования карты
const MapCenter: React.FC<{ center: { lat: number; lon: number }; zoom: number }> = ({ center, zoom }) => {
  const map = useMap()
  useEffect(() => {
    map.setView([center.lat, center.lon], zoom)
  }, [center, zoom, map])
  return null
}

/**
 * Компонент карты для отображения GPS трекинга и маршрутов
 * Использует Leaflet для отображения интерактивных карт
 * Поддерживает Яндекс.Карты и Google Maps через провайдеры тайлов
 */
export const MapView: React.FC<MapViewProps> = ({
  center,
  zoom = 12,
  markers = [],
  route,
  showControls = true,
  height = 400,
  onMarkerClick,
}) => {
  const [mapProvider, setMapProvider] = useState<'yandex' | 'osm'>('osm')
  const [mapError, setMapError] = useState<string | null>(null)

  // Получение URL тайлов в зависимости от провайдера
  const getTileUrl = () => {
    if (mapProvider === 'yandex') {
      // Используем Яндекс.Карты через OSM совместимый API (требует API ключ)
      const apiKey = import.meta.env.VITE_YANDEX_MAPS_API_KEY || ''
      return `https://core-renderer-tiles.maps.yandex.net/tiles?l=map&x={x}&y={y}&z={z}&scale=1&lang=ru_RU`
    } else {
      // OpenStreetMap (по умолчанию)
      return 'https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png'
    }
  }

  // Цвета для маркеров в зависимости от типа
  const getMarkerColor = (color?: string) => {
    const colors: Record<string, string> = {
      primary: '#3b82f6',
      secondary: '#7c3aed',
      success: '#10b981',
      warning: '#f59e0b',
      error: '#ef4444',
    }
    return colors[color || 'primary'] || colors.primary
  }

  // Вычисляем границы для автоматического масштабирования
  const getBounds = () => {
    if (markers.length === 0 && (!route || route.length === 0)) {
      return undefined
    }

    const allPoints = [
      ...markers.map((m) => [m.lat, m.lon] as [number, number]),
      ...(route || []).map((r) => [r.lat, r.lon] as [number, number]),
    ]

    if (allPoints.length === 0) return undefined

    const lats = allPoints.map((p) => p[0])
    const lons = allPoints.map((p) => p[1])

    return [
      [Math.min(...lats), Math.min(...lons)],
      [Math.max(...lats), Math.max(...lons)],
    ] as [[number, number], [number, number]]
  }

  const bounds = getBounds()

  return (
    <Paper sx={{ p: 2, height }}>
      {showControls && (
        <Box sx={{ mb: 2, display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h6">Карта</Typography>
          <Box sx={{ display: 'flex', gap: 1 }}>
            <Chip
              label={`${markers.length} точек`}
              size="small"
              icon={<LocationOnIcon />}
            />
            {route && route.length > 0 && (
              <Chip
                label={`${route.length} точек маршрута`}
                size="small"
                icon={<RouteIcon />}
              />
            )}
            <Button
              size="small"
              onClick={() => setMapProvider(mapProvider === 'yandex' ? 'osm' : 'yandex')}
            >
              {mapProvider === 'yandex' ? 'Яндекс' : 'OSM'}
            </Button>
          </Box>
        </Box>
      )}

      {mapError && (
        <Alert severity="warning" sx={{ mb: 2 }}>
          {mapError}
        </Alert>
      )}

      <Box
        sx={{
          width: '100%',
          height: typeof height === 'number' ? `${height}px` : height,
          borderRadius: 1,
          overflow: 'hidden',
          position: 'relative',
          border: '1px solid',
          borderColor: 'divider',
          zIndex: 0,
        }}
      >
        <MapContainer
          center={[center.lat, center.lon]}
          zoom={zoom}
          style={{ height: '100%', width: '100%' }}
          scrollWheelZoom={true}
          bounds={bounds}
          boundsOptions={{ padding: [20, 20] }}
        >
          <TileLayer
            attribution={
              mapProvider === 'yandex'
                ? '&copy; <a href="https://yandex.ru/maps">Яндекс.Карты</a>'
                : '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
            }
            url={getTileUrl()}
          />
          <MapCenter center={center} zoom={zoom} />

          {/* Маркеры */}
          {markers.map((marker) => {
            const markerColor = getMarkerColor(marker.color)
            const customIcon = L.divIcon({
              className: 'custom-marker',
              html: `
                <div style="
                  background-color: ${markerColor};
                  width: 30px;
                  height: 30px;
                  border-radius: 50% 50% 50% 0;
                  transform: rotate(-45deg);
                  border: 3px solid white;
                  box-shadow: 0 2px 4px rgba(0,0,0,0.3);
                "></div>
              `,
              iconSize: [30, 30],
              iconAnchor: [15, 30],
            })

            return (
              <Marker
                key={marker.id}
                position={[marker.lat, marker.lon]}
                icon={customIcon}
                eventHandlers={{
                  click: () => {
                    if (onMarkerClick) {
                      onMarkerClick(marker.id)
                    }
                  },
                }}
              >
                {marker.label && <Popup>{marker.label}</Popup>}
              </Marker>
            )
          })}

          {/* Маршрут */}
          {route && route.length > 1 && (
            <Polyline
              positions={route.map((point) => [point.lat, point.lon])}
              color="#3b82f6"
              weight={4}
              opacity={0.8}
            />
          )}
        </MapContainer>
      </Box>

      {markers.length > 0 && (
        <Box sx={{ mt: 2 }}>
          <Typography variant="subtitle2" gutterBottom>
            Точки на карте:
          </Typography>
          {markers.map((marker) => (
            <Box
              key={marker.id}
              sx={{
                display: 'flex',
                alignItems: 'center',
                gap: 1,
                py: 0.5,
                cursor: onMarkerClick ? 'pointer' : 'default',
                '&:hover': onMarkerClick
                  ? {
                      backgroundColor: 'action.hover',
                      borderRadius: 1,
                      px: 1,
                    }
                  : {},
              }}
              onClick={() => onMarkerClick && onMarkerClick(marker.id)}
            >
              <LocationOnIcon
                fontSize="small"
                sx={{ color: getMarkerColor(marker.color) }}
              />
              <Typography variant="body2">
                {marker.label || marker.id}: {marker.lat.toFixed(6)}, {marker.lon.toFixed(6)}
              </Typography>
            </Box>
          ))}
        </Box>
      )}
    </Paper>
  )
}


