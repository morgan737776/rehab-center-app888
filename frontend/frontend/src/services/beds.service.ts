import { api } from './api'

export interface WardDto {
  id: string
  name: string
  description?: string
  capacity: number
  floor?: string
  building?: string
  totalBeds: number
  occupiedBeds: number
  availableBeds: number
  beds: BedDto[]
}

export interface BedDto {
  id: string
  bedNumber: string
  status: string
  currentOccupancy?: {
    patientId: string
    patientName: string
    admissionDate: string
    plannedDischargeDate?: string
  }
}

export interface CreateBedDto {
  wardId: string
  bedNumber: string
  status?: string
  notes?: string
}

export interface UpdateBedDto {
  bedNumber?: string
  status?: string
  notes?: string
  wardId?: string
}

export interface CreateWardDto {
  name: string
  description?: string
  capacity: number
  floor?: string
  building?: string
  isActive?: boolean
}

export interface UpdateWardDto {
  name?: string
  description?: string
  capacity?: number
  floor?: string
  building?: string
  isActive?: boolean
}

export interface TransferBedDto {
  targetBedId: string
  patientId?: string
  reason?: string
}

export interface AddToQueueDto {
  patientId: string
  priority: number
  requestedDate: string
  requestedWardId?: string
  notes?: string
}

export interface AssignBedFromQueueDto {
  bedId: string
  admissionDate?: string
  plannedDischargeDate?: string
  admissionReason?: string
}

export const bedsService = {
  async getWards(): Promise<WardDto[]> {
    const response = await api.get<WardDto[]>('/beds/wards')
    return response.data
  },

  async getAll(): Promise<BedDto[]> {
    const response = await api.get<BedDto[]>('/beds')
    return response.data
  },

  async getBedsByWard(wardId: string): Promise<BedDto[]> {
    const response = await api.get<BedDto[]>(`/beds/ward/${wardId}`)
    return response.data
  },

  async getBed(id: string): Promise<any> {
    const response = await api.get(`/beds/${id}`)
    return response.data
  },

  async createBed(data: CreateBedDto): Promise<any> {
    const response = await api.post('/beds', data)
    return response.data
  },

  async updateBed(id: string, data: UpdateBedDto | any): Promise<any> {
    const response = await api.put(`/beds/${id}`, data)
    return response.data
  },

  async transferPatient(bedId: string, data: TransferBedDto): Promise<any> {
    const response = await api.post(`/beds/${bedId}/transfer`, data)
    return response.data
  },

  async createWard(data: CreateWardDto): Promise<any> {
    const response = await api.post('/beds/wards', data)
    return response.data
  },

  async updateWard(id: string, data: UpdateWardDto): Promise<any> {
    const response = await api.put(`/beds/wards/${id}`, data)
    return response.data
  },

  async deleteWard(id: string): Promise<void> {
    await api.delete(`/beds/wards/${id}`)
  },

  async batchUpdateBedNumbers(wardId: string, items: { id: string; bedNumber: string }[]): Promise<any> {
    try {
      const response = await api.put(`/beds/wards/${wardId}/beds`, { beds: items })
      return response.data
    } catch (err: any) {
      // Fallback: если API ещё не поддерживает batch-эндпоинт, обновляем по одному
      if (err?.response?.status === 404) {
        await Promise.all(
          items.map((it) => api.put(`/beds/${it.id}`, { bedNumber: it.bedNumber })),
        )
        return { updated: items.length, fallback: true }
      }
      throw err
    }
  },


  async deleteBed(id: string): Promise<void> {
    await api.delete(`/beds/${id}`)
  },

  async getQueue(): Promise<any[]> {
    const response = await api.get('/beds/queue')
    return response.data
  },

  async addToQueue(data: AddToQueueDto): Promise<any> {
    const response = await api.post('/beds/queue', data)
    return response.data
  },

  async assignBedFromQueue(queueId: string, data: AssignBedFromQueueDto): Promise<any> {
    const response = await api.post(`/beds/queue/${queueId}/assign`, data)
    return response.data
  },

  async updateQueuePriority(queueId: string, priority: number): Promise<any> {
    const response = await api.put(`/beds/queue/${queueId}/priority`, { priority })
    return response.data
  },

  async removeFromQueue(queueId: string): Promise<void> {
    await api.delete(`/beds/queue/${queueId}`)
  },

  async exportBeds(format: 'csv' | 'json' = 'csv'): Promise<Blob | any> {
    const response = await api.get(`/beds/export?format=${format}`, {
      responseType: format === 'csv' ? 'blob' : 'json',
    })
    return response.data
  },

  async getStatistics(): Promise<any> {
    const response = await api.get('/beds/statistics')
    return response.data
  },
}

