/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Главный сервис для управления офлайн режимом
 * Updated: 2025-01-27 - Added isOnline() method
 */

import { indexedDBService } from './IndexedDBService'
import { syncService, SyncResult } from './SyncService'

export interface OfflineOperation {
  id: string
  operation: string
  data: any
  priority: 'high' | 'normal' | 'low'
  timestamp: number
}

export class OfflineService {
  private _isOnline: boolean = navigator.onLine
  private listeners: Array<(isOnline: boolean) => void> = []

  constructor() {
    // Инициализация IndexedDB
    indexedDBService.init().catch((error) => {
      console.error('Failed to initialize IndexedDB:', error)
    })

    // Подписка на события онлайн/офлайн
    window.addEventListener('online', () => {
      this._isOnline = true
      this.notifyListeners(true)
      // Автоматическая синхронизация при восстановлении связи
      syncService.syncUp().catch((error) => {
        console.error('Auto-sync failed:', error)
      })
    })

    window.addEventListener('offline', () => {
      this._isOnline = false
      this.notifyListeners(false)
    })
  }

  /**
   * Проверка онлайн статуса
   */
  isOnlineStatus(): boolean {
    return this._isOnline
  }

  /**
   * Проверка онлайн статуса (алиас для совместимости)
   */
  isOnline(): boolean {
    return this._isOnline
  }

  /**
   * Проверка доступности IndexedDB
   */
  isAvailable(): boolean {
    return 'indexedDB' in window
  }

  /**
   * Подписка на изменения онлайн статуса
   */
  onStatusChange(callback: (isOnline: boolean) => void): () => void {
    this.listeners.push(callback)
    return () => {
      const index = this.listeners.indexOf(callback)
      if (index > -1) {
        this.listeners.splice(index, 1)
      }
    }
  }

  /**
   * Подписка на изменения онлайн статуса (алиас для совместимости)
   */
  onOnlineStatusChange(callback: (isOnline: boolean) => void): () => void {
    return this.onStatusChange(callback)
  }

  /**
   * Инициализация сервиса (для совместимости)
   */
  async init(): Promise<void> {
    // IndexedDB уже инициализируется в конструкторе
    // Этот метод для совместимости с существующим кодом
    await indexedDBService.init()
  }

  private notifyListeners(isOnline: boolean): void {
    this.listeners.forEach((listener) => listener(isOnline))
  }

  /**
   * Добавление операции в очередь синхронизации
   */
  async enqueueOperation(
    operation: string,
    data: any,
    priority: 'high' | 'normal' | 'low' = 'normal'
  ): Promise<string> {
    const operationId = `offline-${Date.now()}-${Math.random().toString(36).substr(2, 9)}`

    const syncOperation = {
      id: operationId,
      operation,
      data,
      timestamp: Date.now(),
      retryCount: 0,
      status: 'pending' as const,
    }

    await indexedDBService.save('syncQueue', syncOperation)

    // Если онлайн, пытаемся сразу синхронизировать операции с высоким приоритетом
    if (this.isOnline && priority === 'high') {
      syncService.syncUp().catch((error) => {
        console.error('High priority sync failed:', error)
      })
    }

    return operationId
  }

  /**
   * Получение данных из локального кэша
   */
  async getFromCache<T>(key: string): Promise<T | null> {
    const cached = await indexedDBService.get<{
      key: string
      data: T
      timestamp: number
      expiresAt: number
    }>('cache', key)

    if (!cached) return null

    // Проверка срока действия
    if (cached.expiresAt < Date.now()) {
      await indexedDBService.delete('cache', key)
      return null
    }

    return cached.data
  }

  /**
   * Сохранение данных в кэш
   */
  async saveToCache<T>(key: string, data: T, ttlMs: number = 3600000): Promise<void> {
    await indexedDBService.save('cache', {
      key,
      data,
      timestamp: Date.now(),
      expiresAt: Date.now() + ttlMs,
    })
  }

  /**
   * Получение данных пациента из локальной БД
   */
  async getPatient(patientId: string): Promise<any | null> {
    return indexedDBService.get('patients', patientId)
  }

  /**
   * Получение документов пациента из локальной БД
   */
  async getPatientDocuments(patientId: string): Promise<any[]> {
    return indexedDBService.getByIndex('clinicalDocuments', 'by-patient', patientId)
  }

  /**
   * Получение случаев обслуживания пациента из локальной БД
   */
  async getPatientEncounters(patientId: string): Promise<any[]> {
    return indexedDBService.getByIndex('encounters', 'by-patient', patientId)
  }

  /**
   * Получение наблюдений пациента из локальной БД
   */
  async getPatientObservations(patientId: string): Promise<any[]> {
    return indexedDBService.getByIndex('clinicalObservations', 'by-patient', patientId)
  }

  /**
   * Синхронизация данных пациента (Sync Down)
   */
  async syncPatientData(patientId: string): Promise<SyncResult> {
    return syncService.syncDown({ patientIds: [patientId] })
  }

  /**
   * Полная синхронизация (Sync Down + Sync Up)
   */
  async fullSync(options: { patientIds?: string[]; lastSyncTime?: Date } = {}): Promise<{
    down: SyncResult
    up: SyncResult
  }> {
    return syncService.fullSync(options)
  }

  /**
   * Получение статистики синхронизации
   */
  async getSyncStats() {
    return syncService.getSyncStats()
  }

  /**
   * Получение планов реабилитации пациента из локальной БД
   */
  async getPatientRehabPlans(patientId: string): Promise<any[]> {
    return indexedDBService.getByIndex('rehabPlans', 'by-patient', patientId)
  }

  /**
   * Получение целей реабилитации из локальной БД
   */
  async getRehabGoals(planId: string): Promise<any[]> {
    return indexedDBService.getByIndex('rehabGoals', 'by-plan', planId)
  }

  /**
   * Получение назначений пациента из локальной БД
   */
  async getPatientOrders(patientId: string): Promise<any[]> {
    return indexedDBService.getByIndex('clinicalOrders', 'by-patient', patientId)
  }

  /**
   * Получение наборов назначений из локальной БД
   */
  async getOrderSets(): Promise<any[]> {
    return indexedDBService.getAll('orderSets')
  }

  /**
   * Очистка локальных данных
   */
  async clearLocalData(): Promise<void> {
    await indexedDBService.clear('patients')
    await indexedDBService.clear('clinicalDocuments')
    await indexedDBService.clear('encounters')
    await indexedDBService.clear('clinicalObservations')
    await indexedDBService.clear('rehabPlans')
    await indexedDBService.clear('rehabGoals')
    await indexedDBService.clear('clinicalOrders')
    await indexedDBService.clear('orderSets')
    await indexedDBService.clear('cache')
    // Очередь синхронизации не очищаем, чтобы не потерять несинхронизированные операции
  }

  /**
   * Очистка очереди синхронизации (только завершенные операции)
   */
  async cleanSyncQueue(): Promise<number> {
    const allOperations = await indexedDBService.getAll<{
      id: string
      status: string
    }>('syncQueue')

    let deletedCount = 0
    for (const operation of allOperations) {
      if (operation.status === 'completed') {
        await indexedDBService.delete('syncQueue', operation.id)
        deletedCount++
      }
    }

    return deletedCount
  }

  /**
   * Получение размера локальной БД
   */
  async getStorageSize(): Promise<number> {
    return indexedDBService.getSize()
  }

  /**
   * Запуск автоматической синхронизации
   */
  startAutoSync(intervalMs: number = 30000): void {
    syncService.startAutoSync(intervalMs)
  }

  /**
   * Остановка автоматической синхронизации
   */
  stopAutoSync(): void {
    syncService.stopAutoSync()
  }

  /**
   * Получение операций из очереди синхронизации (для совместимости)
   */
  async getPendingOperations(): Promise<Array<{
    id: string
    type: string
    payload: any
    priority: 'high' | 'normal' | 'low'
    status: string
    retryCount: number
    maxRetries: number
  }>> {
    const operations = await indexedDBService.getByIndex<{
      id: string
      operation: string
      data: any
      timestamp: number
      retryCount: number
      status: 'pending' | 'syncing' | 'failed' | 'completed'
    }>('syncQueue', 'by-status', 'pending')

    return operations.map((op) => ({
      id: op.id,
      type: op.operation,
      payload: op.data,
      priority: 'normal' as const, // По умолчанию normal, можно расширить схему
      status: op.status,
      retryCount: op.retryCount,
      maxRetries: 5, // По умолчанию 5 попыток
    }))
  }

  /**
   * Обновление статуса операции (для совместимости)
   */
  async updateOperationStatus(operationId: string, status: 'pending' | 'processing' | 'completed' | 'failed'): Promise<void> {
    const operation = await indexedDBService.get<{
      id: string
      operation: string
      data: any
      timestamp: number
      retryCount: number
      status: 'pending' | 'syncing' | 'failed' | 'completed'
    }>('syncQueue', operationId)

    if (operation) {
      // Преобразуем статус из operationQueue в статус syncQueue
      let syncStatus: 'pending' | 'syncing' | 'failed' | 'completed' = 'pending'
      if (status === 'processing') {
        syncStatus = 'syncing'
      } else if (status === 'completed') {
        syncStatus = 'completed'
      } else if (status === 'failed') {
        syncStatus = 'failed'
      }

      operation.status = syncStatus
      await indexedDBService.save('syncQueue', operation)
    }
  }
}

export const offlineService = new OfflineService()

