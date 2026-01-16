/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Сервис для синхронизации данных (Sync Down / Sync Up)
 */

import { indexedDBService } from './IndexedDBService'
import axios from 'axios'

// Получаем базовый URL из переменных окружения или используем относительный путь
const API_BASE_URL = import.meta.env.VITE_API_URL || '/api'

export interface SyncOperation {
  id: string
  operation: string
  data: any
  timestamp: number
  retryCount: number
  status: 'pending' | 'syncing' | 'failed' | 'completed'
}

export interface SyncResult {
  success: boolean
  synced: number
  failed: number
  errors: Array<{ operationId: string; error: string }>
}

export class SyncService {
  private isSyncing = false
  private syncInterval: number | null = null

  /**
   * Sync Down - Загрузка данных с сервера в локальную БД
   */
  async syncDown(options: {
    patientIds?: string[]
    lastSyncTime?: Date
    force?: boolean
  } = {}): Promise<SyncResult> {
    const result: SyncResult = {
      success: true,
      synced: 0,
      failed: 0,
      errors: [],
    }

    try {
      // Загрузка пациентов
      if (options.patientIds && options.patientIds.length > 0) {
        for (const patientId of options.patientIds) {
          try {
            const patient = await axios.get(`${API_BASE_URL}/patients/${patientId}`)
            await indexedDBService.save('patients', patient.data)
            result.synced++

            // Загрузка документов пациента
            const documents = await axios.get(`${API_BASE_URL}/clinical/clinicaldocuments/patient/${patientId}`)
            for (const doc of documents.data) {
              await indexedDBService.save('clinicalDocuments', doc)
            }
            result.synced += documents.data.length

            // Загрузка случаев обслуживания
            const encounters = await axios.get(`${API_BASE_URL}/clinical/encounters/patient/${patientId}`)
            for (const encounter of encounters.data) {
              await indexedDBService.save('encounters', encounter)
            }
            result.synced += encounters.data.length

            // Загрузка наблюдений
            const observations = await axios.get(`${API_BASE_URL}/clinical/observations/patient/${patientId}`)
            for (const obs of observations.data) {
              await indexedDBService.save('clinicalObservations', obs)
            }
            result.synced += observations.data.length

            // Загрузка планов реабилитации
            try {
              const rehabPlans = await axios.get(`${API_BASE_URL}/rehab/plans`, {
                params: { patientId },
              })
              for (const plan of rehabPlans.data.items || rehabPlans.data || []) {
                await indexedDBService.save('rehabPlans', plan)
              }
              result.synced += rehabPlans.data.items?.length || rehabPlans.data?.length || 0
            } catch (error) {
              // Игнорируем ошибки загрузки планов реабилитации (может быть недоступно)
              console.warn('Failed to sync rehab plans:', error)
            }

            // Загрузка назначений
            try {
              const orders = await axios.get(`${API_BASE_URL}/clinical/orders`, {
                params: { patientId },
              })
              for (const order of orders.data.items || orders.data || []) {
                await indexedDBService.save('clinicalOrders', order)
              }
              result.synced += orders.data.items?.length || orders.data?.length || 0
            } catch (error) {
              // Игнорируем ошибки загрузки назначений
              console.warn('Failed to sync orders:', error)
            }
          } catch (error) {
            result.failed++
            result.errors.push({
              operationId: `sync-patient-${patientId}`,
              error: error instanceof Error ? error.message : 'Unknown error',
            })
          }
        }
      } else {
        // Загрузка всех данных (для полной синхронизации)
        try {
          const patients = await axios.get(`${API_BASE_URL}/patients`, {
            params: { pageSize: 1000 },
          })
          for (const patient of patients.data.items || patients.data) {
            await indexedDBService.save('patients', patient)
          }
          result.synced += patients.data.items?.length || patients.data.length || 0
        } catch (error) {
          result.failed++
          result.errors.push({
            operationId: 'sync-all-patients',
            error: error instanceof Error ? error.message : 'Unknown error',
          })
        }

        // Загрузка наборов назначений (глобальные данные)
        try {
          const orderSets = await axios.get(`${API_BASE_URL}/clinical/ordersets`)
          for (const orderSet of orderSets.data.items || orderSets.data || []) {
            await indexedDBService.save('orderSets', orderSet)
          }
          result.synced += orderSets.data.items?.length || orderSets.data?.length || 0
        } catch (error) {
          // Игнорируем ошибки загрузки наборов назначений
          console.warn('Failed to sync order sets:', error)
        }
      }

      // Сохранение времени последней синхронизации
      await indexedDBService.save('cache', {
        key: 'lastSyncTime',
        data: new Date().toISOString(),
        timestamp: Date.now(),
        expiresAt: Date.now() + 7 * 24 * 60 * 60 * 1000, // 7 дней
      })
    } catch (error) {
      result.success = false
      result.errors.push({
        operationId: 'sync-down',
        error: error instanceof Error ? error.message : 'Unknown error',
      })
    }

    return result
  }

  /**
   * Sync Up - Отправка локальных изменений на сервер
   */
  async syncUp(): Promise<SyncResult> {
    const result: SyncResult = {
      success: true,
      synced: 0,
      failed: 0,
      errors: [],
    }

    if (this.isSyncing) {
      return result
    }

    this.isSyncing = true

    try {
      // Получаем все операции из очереди синхронизации
      const pendingOperations = await indexedDBService.getByIndex<SyncOperation>(
        'syncQueue',
        'by-status',
        'pending'
      )

      for (const operation of pendingOperations) {
        try {
          // Обновляем статус на "синхронизация"
          operation.status = 'syncing'
          await indexedDBService.save('syncQueue', operation)

          // Выполняем операцию в зависимости от типа
          let response: any

          switch (operation.operation) {
            case 'CREATE_CLINICAL_DOCUMENT':
              response = await axios.post(`${API_BASE_URL}/clinical/clinicaldocuments`, operation.data.document)
              break
            case 'UPDATE_CLINICAL_DOCUMENT':
              response = await axios.put(
                `${API_BASE_URL}/clinical/clinicaldocuments/${operation.data.documentId}`,
                operation.data.document
              )
              break
            case 'SIGN_CLINICAL_DOCUMENT':
              response = await axios.post(
                `${API_BASE_URL}/clinical/clinicaldocuments/${operation.data.documentId}/sign`,
                operation.data.signatureData
              )
              break
            case 'CREATE_CLINICAL_OBSERVATION':
              response = await axios.post(`${API_BASE_URL}/clinical/observations`, operation.data.observation)
              break
            case 'CREATE_ENCOUNTER':
              response = await axios.post(`${API_BASE_URL}/clinical/encounters`, operation.data.encounter)
              break
            case 'UPDATE_ENCOUNTER':
              response = await axios.put(
                `${API_BASE_URL}/clinical/encounters/${operation.data.encounterId}`,
                operation.data.encounter
              )
              break
            case 'COMPLETE_ENCOUNTER':
              response = await axios.post(
                `${API_BASE_URL}/clinical/encounters/${operation.data.encounterId}/complete`,
                operation.data.completionData
              )
              break
            case 'CREATE_REHAB_PLAN':
              response = await axios.post(`${API_BASE_URL}/rehab/plans`, operation.data.plan)
              break
            case 'UPDATE_REHAB_PLAN':
              response = await axios.put(
                `${API_BASE_URL}/rehab/plans/${operation.data.planId}`,
                operation.data.plan
              )
              break
            case 'CREATE_REHAB_GOAL':
              response = await axios.post(`${API_BASE_URL}/rehab/goals`, operation.data.goal)
              break
            case 'UPDATE_REHAB_GOAL':
              response = await axios.put(
                `${API_BASE_URL}/rehab/goals/${operation.data.goalId}`,
                operation.data.goal
              )
              break
            case 'CREATE_CLINICAL_ORDER':
              response = await axios.post(`${API_BASE_URL}/clinical/orders`, operation.data.order)
              break
            case 'EXECUTE_ORDER':
              response = await axios.post(
                `${API_BASE_URL}/clinical/orderexecutions`,
                operation.data.execution
              )
              break
            case 'BATCH_EXECUTE_ORDERS':
              response = await axios.post(
                `${API_BASE_URL}/clinical/orderexecutions/batch-execute`,
                operation.data.batchData
              )
              break
            default:
              throw new Error(`Unknown operation: ${operation.operation}`)
          }

          // Помечаем операцию как выполненную
          operation.status = 'completed'
          await indexedDBService.save('syncQueue', operation)
          result.synced++

          // Удаляем операцию из очереди после успешной синхронизации
          await indexedDBService.delete('syncQueue', operation.id)
        } catch (error) {
          operation.status = 'failed'
          operation.retryCount++
          await indexedDBService.save('syncQueue', operation)

          result.failed++
          result.errors.push({
            operationId: operation.id,
            error: error instanceof Error ? error.message : 'Unknown error',
          })

          // Если операция провалилась слишком много раз, помечаем как критическую ошибку
          if (operation.retryCount >= 5) {
            console.error(`Operation ${operation.id} failed after ${operation.retryCount} retries`)
          }
        }
      }
    } catch (error) {
      result.success = false
      result.errors.push({
        operationId: 'sync-up',
        error: error instanceof Error ? error.message : 'Unknown error',
      })
    } finally {
      this.isSyncing = false
    }

    return result
  }

  /**
   * Автоматическая синхронизация (периодическая)
   */
  startAutoSync(intervalMs: number = 30000): void {
    if (this.syncInterval) {
      this.stopAutoSync()
    }

    this.syncInterval = window.setInterval(async () => {
      if (navigator.onLine && !this.isSyncing) {
        await this.syncUp()
      }
    }, intervalMs)
  }

  /**
   * Остановка автоматической синхронизации
   */
  stopAutoSync(): void {
    if (this.syncInterval) {
      clearInterval(this.syncInterval)
      this.syncInterval = null
    }
  }

  /**
   * Полная синхронизация (Sync Down + Sync Up)
   */
  async fullSync(options: {
    patientIds?: string[]
    lastSyncTime?: Date
  } = {}): Promise<{ down: SyncResult; up: SyncResult }> {
    const down = await this.syncDown(options)
    const up = await this.syncUp()

    return { down, up }
  }

  /**
   * Получение статистики синхронизации
   */
  async getSyncStats(): Promise<{
    pending: number
    syncing: number
    failed: number
    completed: number
  }> {
    const allOperations = await indexedDBService.getAll<SyncOperation>('syncQueue')

    return {
      pending: allOperations.filter((op) => op.status === 'pending').length,
      syncing: allOperations.filter((op) => op.status === 'syncing').length,
      failed: allOperations.filter((op) => op.status === 'failed').length,
      completed: allOperations.filter((op) => op.status === 'completed').length,
    }
  }
}

export const syncService = new SyncService()

