/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Сервис для работы с IndexedDB для локального хранения данных
 */

interface DatabaseSchema {
  patients: {
    key: string // patientId
    value: any // Patient data
    indexes: { 'by-name': string }
  }
  clinicalDocuments: {
    key: string // documentId
    value: any // ClinicalDocument
    indexes: { 'by-patient': string; 'by-encounter': string; 'by-date': Date }
  }
  encounters: {
    key: string // encounterId
    value: any // Encounter
    indexes: { 'by-patient': string; 'by-date': Date }
  }
  clinicalObservations: {
    key: string // observationId
    value: any // ClinicalObservation
    indexes: { 'by-patient': string; 'by-date': Date }
  }
  rehabPlans: {
    key: string // planId
    value: any // RehabPlan
    indexes: { 'by-patient': string; 'by-course': string; 'by-date': Date }
  }
  rehabGoals: {
    key: string // goalId
    value: any // RehabGoal
    indexes: { 'by-plan': string; 'by-patient': string; 'by-status': string }
  }
  clinicalOrders: {
    key: string // orderId
    value: any // ClinicalOrder
    indexes: { 'by-patient': string; 'by-encounter': string; 'by-status': string }
  }
  orderSets: {
    key: string // orderSetId
    value: any // OrderSet
    indexes: { 'by-category': string }
  }
  syncQueue: {
    key: string // operationId
    value: {
      id: string
      operation: string
      data: any
      timestamp: number
      retryCount: number
      status: 'pending' | 'syncing' | 'failed' | 'completed'
    }
    indexes: { 'by-status': string; 'by-timestamp': number }
  }
  cache: {
    key: string // cacheKey (e.g., 'patients-list-2025-01-27')
    value: {
      key: string
      data: any
      timestamp: number
      expiresAt: number
    }
    indexes: { 'by-expires': number }
  }
}

type StoreName = keyof DatabaseSchema

const DB_NAME = 'RehabCenterDB'
const DB_VERSION = 2 // Увеличиваем версию для миграции

export class IndexedDBService {
  private db: IDBDatabase | null = null
  private initPromise: Promise<void> | null = null

  /**
   * Инициализация базы данных
   */
  async init(): Promise<void> {
    if (this.db) return Promise.resolve()
    if (this.initPromise) return this.initPromise

    this.initPromise = new Promise((resolve, reject) => {
      const request = indexedDB.open(DB_NAME, DB_VERSION)

      request.onerror = () => reject(request.error)
      request.onsuccess = () => {
        this.db = request.result
        resolve()
      }

      request.onupgradeneeded = (event) => {
        const db = (event.target as IDBOpenDBRequest).result
        const oldVersion = event.oldVersion || 0

        // Таблица пациентов
        if (!db.objectStoreNames.contains('patients')) {
          const patientsStore = db.createObjectStore('patients', { keyPath: 'id' })
          patientsStore.createIndex('by-name', 'fullName', { unique: false })
        }

        // Таблица клинических документов
        if (!db.objectStoreNames.contains('clinicalDocuments')) {
          const docsStore = db.createObjectStore('clinicalDocuments', { keyPath: 'id' })
          if (!docsStore.indexNames.contains('by-patient')) {
            docsStore.createIndex('by-patient', 'patientId', { unique: false })
          }
          if (!docsStore.indexNames.contains('by-encounter')) {
            docsStore.createIndex('by-encounter', 'encounterId', { unique: false })
          }
          if (!docsStore.indexNames.contains('by-date')) {
            docsStore.createIndex('by-date', 'examinationDate', { unique: false })
          }
        }

        // Таблица случаев обслуживания
        if (!db.objectStoreNames.contains('encounters')) {
          const encountersStore = db.createObjectStore('encounters', { keyPath: 'id' })
          if (!encountersStore.indexNames.contains('by-patient')) {
            encountersStore.createIndex('by-patient', 'patientId', { unique: false })
          }
          if (!encountersStore.indexNames.contains('by-date')) {
            encountersStore.createIndex('by-date', 'startTime', { unique: false })
          }
        }

        // Таблица клинических наблюдений
        if (!db.objectStoreNames.contains('clinicalObservations')) {
          const obsStore = db.createObjectStore('clinicalObservations', { keyPath: 'id' })
          if (!obsStore.indexNames.contains('by-patient')) {
            obsStore.createIndex('by-patient', 'patientId', { unique: false })
          }
          if (!obsStore.indexNames.contains('by-date')) {
            obsStore.createIndex('by-date', 'effectiveDateTime', { unique: false })
          }
        }

        // Таблица планов реабилитации (новая в версии 2)
        if (!db.objectStoreNames.contains('rehabPlans')) {
          const plansStore = db.createObjectStore('rehabPlans', { keyPath: 'id' })
          plansStore.createIndex('by-patient', 'patientId', { unique: false })
          plansStore.createIndex('by-course', 'rehabilitationCourseId', { unique: false })
          plansStore.createIndex('by-date', 'createdAt', { unique: false })
        }

        // Таблица целей реабилитации (новая в версии 2)
        if (!db.objectStoreNames.contains('rehabGoals')) {
          const goalsStore = db.createObjectStore('rehabGoals', { keyPath: 'id' })
          goalsStore.createIndex('by-plan', 'rehabPlanId', { unique: false })
          goalsStore.createIndex('by-patient', 'patientId', { unique: false })
          goalsStore.createIndex('by-status', 'status', { unique: false })
        }

        // Таблица клинических назначений (новая в версии 2)
        if (!db.objectStoreNames.contains('clinicalOrders')) {
          const ordersStore = db.createObjectStore('clinicalOrders', { keyPath: 'id' })
          ordersStore.createIndex('by-patient', 'patientId', { unique: false })
          ordersStore.createIndex('by-encounter', 'encounterId', { unique: false })
          ordersStore.createIndex('by-status', 'status', { unique: false })
        }

        // Таблица наборов назначений (новая в версии 2)
        if (!db.objectStoreNames.contains('orderSets')) {
          const orderSetsStore = db.createObjectStore('orderSets', { keyPath: 'id' })
          orderSetsStore.createIndex('by-category', 'category', { unique: false })
        }

        // Таблица очереди синхронизации
        if (!db.objectStoreNames.contains('syncQueue')) {
          const syncStore = db.createObjectStore('syncQueue', { keyPath: 'id' })
          if (!syncStore.indexNames.contains('by-status')) {
            syncStore.createIndex('by-status', 'status', { unique: false })
          }
          if (!syncStore.indexNames.contains('by-timestamp')) {
            syncStore.createIndex('by-timestamp', 'timestamp', { unique: false })
          }
        }

        // Таблица кэша
        if (!db.objectStoreNames.contains('cache')) {
          const cacheStore = db.createObjectStore('cache', { keyPath: 'key' })
          if (!cacheStore.indexNames.contains('by-expires')) {
            cacheStore.createIndex('by-expires', 'expiresAt', { unique: false })
          }
        }
      }
    })

    return this.initPromise
  }

  /**
   * Сохранение данных в таблицу
   */
  async save<T>(storeName: StoreName, data: T): Promise<void> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction([storeName], 'readwrite')
      const store = transaction.objectStore(storeName)
      const request = store.put(data)

      request.onsuccess = () => resolve()
      request.onerror = () => reject(request.error)
    })
  }

  /**
   * Получение данных по ключу
   */
  async get<T>(storeName: StoreName, key: string): Promise<T | null> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction([storeName], 'readonly')
      const store = transaction.objectStore(storeName)
      const request = store.get(key)

      request.onsuccess = () => resolve(request.result || null)
      request.onerror = () => reject(request.error)
    })
  }

  /**
   * Получение всех данных из таблицы
   */
  async getAll<T>(storeName: StoreName): Promise<T[]> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction([storeName], 'readonly')
      const store = transaction.objectStore(storeName)
      const request = store.getAll()

      request.onsuccess = () => resolve(request.result || [])
      request.onerror = () => reject(request.error)
    })
  }

  /**
   * Получение данных по индексу
   */
  async getByIndex<T>(
    storeName: StoreName,
    indexName: string,
    value: any
  ): Promise<T[]> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction([storeName], 'readonly')
      const store = transaction.objectStore(storeName)
      const index = store.index(indexName)
      const request = index.getAll(value)

      request.onsuccess = () => resolve(request.result || [])
      request.onerror = () => reject(request.error)
    })
  }

  /**
   * Удаление данных по ключу
   */
  async delete(storeName: StoreName, key: string): Promise<void> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction([storeName], 'readwrite')
      const store = transaction.objectStore(storeName)
      const request = store.delete(key)

      request.onsuccess = () => resolve()
      request.onerror = () => reject(request.error)
    })
  }

  /**
   * Очистка таблицы
   */
  async clear(storeName: StoreName): Promise<void> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction([storeName], 'readwrite')
      const store = transaction.objectStore(storeName)
      const request = store.clear()

      request.onsuccess = () => resolve()
      request.onerror = () => reject(request.error)
    })
  }

  /**
   * Получение размера базы данных (приблизительно)
   */
  async getSize(): Promise<number> {
    if (!navigator.storage || !navigator.storage.estimate) {
      return 0
    }

    const estimate = await navigator.storage.estimate()
    return estimate.usage || 0
  }

  /**
   * Очистка устаревших записей кэша
   */
  async cleanExpiredCache(): Promise<number> {
    await this.init()
    if (!this.db) throw new Error('Database not initialized')

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction(['cache'], 'readwrite')
      const store = transaction.objectStore('cache')
      const index = store.index('by-expires')
      const now = Date.now()
      const range = IDBKeyRange.upperBound(now)
      const request = index.openCursor(range)

      let deletedCount = 0

      request.onsuccess = (event) => {
        const cursor = (event.target as IDBRequest<IDBCursorWithValue>).result
        if (cursor) {
          cursor.delete()
          deletedCount++
          cursor.continue()
        } else {
          resolve(deletedCount)
        }
      }

      request.onerror = () => reject(request.error)
    })
  }
}

export const indexedDBService = new IndexedDBService()

