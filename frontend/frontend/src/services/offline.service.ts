/**
 * ⭐ АВТОНОМНЫЙ РЕЖИМ (Offline Mode v4.1)
 * Главный сервис для управления офлайн режимом
 * Экспортирует улучшенный OfflineService с поддержкой IndexedDB
 */

export { offlineService, OfflineService } from './offline/OfflineService'
export { indexedDBService, IndexedDBService } from './offline/IndexedDBService'
export { syncService, SyncService } from './offline/SyncService'
export type { SyncOperation, SyncResult } from './offline/SyncService'
export type { OfflineOperation } from './offline/OfflineService'
