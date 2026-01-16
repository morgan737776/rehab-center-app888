// Утилиты для офлайн-хранилища данных (IndexedDB)
export class OfflineStorage {
  private dbName = 'RehabCenterOffline'
  private version = 1
  private db: IDBDatabase | null = null

  async init(): Promise<void> {
    return new Promise((resolve, reject) => {
      const request = indexedDB.open(this.dbName, this.version)

      request.onerror = () => reject(request.error)
      request.onsuccess = () => {
        this.db = request.result
        resolve()
      }

      request.onupgradeneeded = (event) => {
        const db = (event.target as IDBOpenDBRequest).result

        // Создаем хранилище для визитов
        if (!db.objectStoreNames.contains('visits')) {
          const visitsStore = db.createObjectStore('visits', { keyPath: 'id', autoIncrement: true })
          visitsStore.createIndex('timestamp', 'timestamp', { unique: false })
          visitsStore.createIndex('status', 'status', { unique: false })
        }

        // Создаем хранилище для отчетов
        if (!db.objectStoreNames.contains('reports')) {
          const reportsStore = db.createObjectStore('reports', { keyPath: 'id', autoIncrement: true })
          reportsStore.createIndex('visitId', 'visitId', { unique: false })
          reportsStore.createIndex('timestamp', 'timestamp', { unique: false })
        }

        // Создаем хранилище для GPS точек
        if (!db.objectStoreNames.contains('gpsPoints')) {
          const gpsStore = db.createObjectStore('gpsPoints', { keyPath: 'id', autoIncrement: true })
          gpsStore.createIndex('visitId', 'visitId', { unique: false })
          gpsStore.createIndex('timestamp', 'timestamp', { unique: false })
        }
      }
    })
  }

  async saveVisit(visit: any): Promise<number> {
    if (!this.db) await this.init()

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction(['visits'], 'readwrite')
      const store = transaction.objectStore('visits')
      const request = store.add({ ...visit, timestamp: Date.now(), offline: true })

      request.onsuccess = () => resolve(request.result as number)
      request.onerror = () => reject(request.error)
    })
  }

  async getOfflineVisits(): Promise<any[]> {
    if (!this.db) await this.init()

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction(['visits'], 'readonly')
      const store = transaction.objectStore('visits')
      const index = store.index('timestamp')
      const request = index.getAll()

      request.onsuccess = () => resolve(request.result)
      request.onerror = () => reject(request.error)
    })
  }

  async removeVisit(id: number): Promise<void> {
    if (!this.db) await this.init()

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction(['visits'], 'readwrite')
      const store = transaction.objectStore('visits')
      const request = store.delete(id)

      request.onsuccess = () => resolve()
      request.onerror = () => reject(request.error)
    })
  }

  async saveReport(report: any): Promise<number> {
    if (!this.db) await this.init()

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction(['reports'], 'readwrite')
      const store = transaction.objectStore('reports')
      const request = store.add({ ...report, timestamp: Date.now(), offline: true })

      request.onsuccess = () => resolve(request.result as number)
      request.onerror = () => reject(request.error)
    })
  }

  async saveGPSPoint(point: any): Promise<number> {
    if (!this.db) await this.init()

    return new Promise((resolve, reject) => {
      const transaction = this.db!.transaction(['gpsPoints'], 'readwrite')
      const store = transaction.objectStore('gpsPoints')
      const request = store.add({ ...point, timestamp: Date.now() })

      request.onsuccess = () => resolve(request.result as number)
      request.onerror = () => reject(request.error)
    })
  }

  async syncOfflineData(): Promise<void> {
    const visits = await this.getOfflineVisits()
    
    for (const visit of visits) {
      try {
        const response = await fetch('/api/mobile-visits', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(visit)
        })
        
        if (response.ok) {
          await this.removeVisit(visit.id)
        }
      } catch (error) {
        console.error('Sync error:', error)
      }
    }
  }
}

export const offlineStorage = new OfflineStorage()





