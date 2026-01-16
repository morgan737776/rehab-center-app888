// src/services/operationQueue.service.ts
import { api } from './api'
import { offlineService, type OperationQueueItem } from './offline.service'

/**
 * Сервис для синхронизации операций из очереди при восстановлении подключения
 */
class OperationQueueService {
  private syncInterval: NodeJS.Timeout | null = null
  private isSyncing = false

  /**
   * Начинает периодическую синхронизацию операций из очереди
   */
  startSync(intervalMs: number = 5000): void {
    if (this.syncInterval) {
      return
    }

    this.syncInterval = setInterval(() => {
      if (offlineService.isOnline() && !this.isSyncing) {
        this.syncOperations().catch((error) => {
          console.error('[OperationQueueService] Error syncing operations:', error)
        })
      }
    }, intervalMs)
  }

  /**
   * Останавливает синхронизацию операций
   */
  stopSync(): void {
    if (this.syncInterval) {
      clearInterval(this.syncInterval)
      this.syncInterval = null
    }
  }

  /**
   * Синхронизирует операции из очереди
   */
  async syncOperations(): Promise<void> {
    if (!offlineService.isOnline() || this.isSyncing) {
      return
    }

    this.isSyncing = true

    try {
      const pendingOperations = await offlineService.getPendingOperations()

      // Сортируем по приоритету: high -> normal -> low
      const sortedOperations = pendingOperations.sort((a, b) => {
        const priorityOrder = { high: 3, normal: 2, low: 1 }
        return priorityOrder[b.priority] - priorityOrder[a.priority]
      })

      for (const operation of sortedOperations) {
        try {
          await this.processOperation(operation)
        } catch (error) {
          console.error(`[OperationQueueService] Failed to process operation ${operation.id}:`, error)
          
          // Если операция достигла максимального количества попыток, помечаем как failed
          if (operation.retryCount >= operation.maxRetries) {
            await offlineService.updateOperationStatus(operation.id, 'failed')
          }
        }
      }
    } finally {
      this.isSyncing = false
    }
  }

  /**
   * Обрабатывает операцию из очереди
   */
  private async processOperation(operation: OperationQueueItem): Promise<void> {
    if (operation.status !== 'pending') {
      return
    }

    // Помечаем операцию как обрабатываемую
    await offlineService.updateOperationStatus(operation.id, 'processing')

    try {
      // Выполняем операцию в зависимости от типа
      switch (operation.type) {
        case 'CREATE_CLINICAL_DOCUMENT':
          await this.createClinicalDocument(operation.payload as any)
          break
        case 'UPDATE_CLINICAL_DOCUMENT':
          await this.updateClinicalDocument(operation.payload as any)
          break
        case 'CREATE_CLINICAL_ORDER':
          await this.createClinicalOrder(operation.payload as any)
          break
        case 'UPDATE_CLINICAL_ORDER':
          await this.updateClinicalOrder(operation.payload as any)
          break
        default:
          console.warn(`[OperationQueueService] Unknown operation type: ${operation.type}`)
          await offlineService.updateOperationStatus(operation.id, 'failed')
          return
      }

      // Помечаем операцию как выполненную
      await offlineService.updateOperationStatus(operation.id, 'completed')
    } catch (error: any) {
      console.error(`[OperationQueueService] Error processing operation ${operation.id}:`, error)
      
      // Если это сетевая ошибка, оставляем операцию в очереди для повторной попытки
      if (this.isNetworkError(error)) {
        throw error
      }

      // Для других ошибок помечаем как failed
      await offlineService.updateOperationStatus(operation.id, 'failed')
    }
  }

  /**
   * Создает клинический документ
   */
  private async createClinicalDocument(payload: { document: any }): Promise<void> {
    const response = await api.post('/clinical/clinicaldocuments', payload.document)
    return response.data
  }

  /**
   * Обновляет клинический документ
   */
  private async updateClinicalDocument(payload: { documentId: string; document: any }): Promise<void> {
    const response = await api.put(`/clinical/clinicaldocuments/${payload.documentId}`, payload.document)
    return response.data
  }

  /**
   * Создает клиническое назначение
   */
  private async createClinicalOrder(payload: { order: any }): Promise<void> {
    const response = await api.post('/clinical/clinicalorders', payload.order)
    return response.data
  }

  /**
   * Обновляет клиническое назначение
   */
  private async updateClinicalOrder(payload: { orderId: string; order: any }): Promise<void> {
    const response = await api.put(`/clinical/clinicalorders/${payload.orderId}`, payload.order)
    return response.data
  }

  /**
   * Проверяет, является ли ошибка сетевой
   */
  private isNetworkError(error: any): boolean {
    if (!error) {
      return false
    }

    // Axios network error
    if (error.message === 'Network Error' || error.code === 'ERR_NETWORK') {
      return true
    }

    // Нет ответа от сервера (timeout, connection refused, etc.)
    if (!error.response) {
      return true
    }

    // 408 Request Timeout
    if (error.response?.status === 408) {
      return true
    }

    // 503 Service Unavailable
    if (error.response?.status === 503) {
      return true
    }

    return false
  }
}

export const operationQueueService = new OperationQueueService()

