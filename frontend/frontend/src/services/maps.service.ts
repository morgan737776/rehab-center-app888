import { api } from './api'

export interface RouteInfo {
  distanceKm: number
  distanceMeters: number
  durationMinutes: number
  durationSeconds: number
  polyline?: RoutePoint[]
}

export interface RoutePoint {
  lat: number
  lon: number
}

export interface GeocodingResult {
  latitude: number
  longitude: number
  formattedAddress?: string
}

export interface CalculateRouteWithWaypointsDto {
  originLat: number
  originLon: number
  waypoints: Waypoint[]
}

export interface Waypoint {
  lat: number
  lon: number
}

export const mapsService = {
  async calculateRoute(
    originLat: number,
    originLon: number,
    destLat: number,
    destLon: number,
    provider: 'yandex' | 'google' = 'yandex'
  ): Promise<RouteInfo> {
    const response = await api.get<RouteInfo>('/maps/route', {
      params: { originLat, originLon, destLat, destLon, provider },
    })
    return response.data
  },

  async calculateRouteWithWaypoints(
    data: CalculateRouteWithWaypointsDto,
    provider: 'yandex' | 'google' = 'yandex'
  ): Promise<RouteInfo> {
    const response = await api.post<RouteInfo>('/maps/route/waypoints', data, {
      params: { provider },
    })
    return response.data
  },

  async geocode(address: string, provider: 'yandex' | 'google' = 'yandex'): Promise<GeocodingResult> {
    const response = await api.get<GeocodingResult>('/maps/geocode', {
      params: { address, provider },
    })
    return response.data
  },

  async reverseGeocode(
    lat: number,
    lon: number,
    provider: 'yandex' | 'google' = 'yandex'
  ): Promise<string> {
    const response = await api.get<{ address: string }>('/maps/reverse-geocode', {
      params: { lat, lon, provider },
    })
    return response.data.address
  },
}






