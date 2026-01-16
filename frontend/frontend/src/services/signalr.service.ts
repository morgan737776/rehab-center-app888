import { HubConnection, HubConnectionBuilder, HubConnectionState, HttpTransportType, LogLevel } from '@microsoft/signalr'
import { logger } from '@/utils/logger'
import { authService } from './auth.service'

// Определяем API URL динамически на основе текущего хоста
function getApiUrl(): string {
  const envUrl = import.meta.env.VITE_API_URL
  if (envUrl && !envUrl.startsWith('/')) {
    return envUrl
  }
  
  const hostname = window.location.hostname
  const isLocalNetwork = hostname !== 'localhost' && hostname !== '127.0.0.1' && hostname !== '::1'
  
  if (isLocalNetwork) {
    const protocol = window.location.protocol
    // Всегда используем порт 5000 для API при доступе по IP
    return `${protocol}//${hostname}:5000/api`
  }
  
  return '/api'
}

const API_URL = getApiUrl()
// Для относительных путей используем пустой BASE_URL, иначе удаляем /api
const BASE_URL = API_URL.startsWith('/') ? '' : API_URL.replace('/api', '')

// Кэш для результата проверки health (TTL 5 секунд)
let healthCheckCache: { result: boolean; timestamp: number } | null = null
const HEALTH_CHECK_CACHE_TTL = 5000 // 5 секунд

async function isApiOnline(timeoutMs = 3000): Promise<boolean> {
  // Проверяем кэш
  if (healthCheckCache && Date.now() - healthCheckCache.timestamp < HEALTH_CHECK_CACHE_TTL) {
    return healthCheckCache.result
  }

  try {
    const controller = new AbortController()
    const timer = setTimeout(() => controller.abort(), timeoutMs)
    // Используем относительный путь для прокси
    const healthUrl = BASE_URL ? `${BASE_URL}/health` : '/health'
    const res = await fetch(healthUrl, { signal: controller.signal, cache: 'no-store' })
    clearTimeout(timer)
    const result = res.ok
    
    // Сохраняем в кэш
    healthCheckCache = { result, timestamp: Date.now() }
    return result
  } catch {
    const result = false
    // Сохраняем в кэш даже при ошибке (но с меньшим TTL)
    healthCheckCache = { result, timestamp: Date.now() }
    return result
  }
}

export class SignalRService {
  private _scheduleConnection: HubConnection | null = null
  private _notificationConnection: HubConnection | null = null
  private _staffStatusConnection: HubConnection | null = null
  private _messagesConnection: HubConnection | null = null
  private _documentCollaborationConnection: HubConnection | null = null

  get scheduleConnection(): HubConnection | null {
    return this._scheduleConnection
  }

  get notificationConnection(): HubConnection | null {
    return this._notificationConnection
  }

  get staffStatusConnection(): HubConnection | null {
    return this._staffStatusConnection
  }

  get messagesConnection(): HubConnection | null {
    return this._messagesConnection
  }

  get documentCollaborationConnection(): HubConnection | null {
    return this._documentCollaborationConnection
  }

  getMessagesConnection(): HubConnection | null {
    return this._messagesConnection
  }
  
  // Колбэки для обработчиков событий
  private staffStatusCallbacks: Set<(data: any) => void> = new Set()

  private createConnection(hubPath: string): HubConnection {
    const token = authService.getAccessToken()
    // Используем относительный путь для прокси, если BASE_URL пустой
    const hubUrl = BASE_URL ? `${BASE_URL}${hubPath}` : hubPath
    return new HubConnectionBuilder()
      .withUrl(hubUrl, {
        accessTokenFactory: () => token || '',
        skipNegotiation: false,
        // Оптимизация: предпочитаем WebSockets, fallback на LongPolling
        transport: HttpTransportType.WebSockets | HttpTransportType.LongPolling,
        withCredentials: true,
        // Оптимизация: увеличиваем таймауты для стабильности
        timeout: 30000, // 30 секунд
      })
      .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: (retryContext) => {
          // Экспоненциальная задержка с максимумом 30 секунд
          if (retryContext.previousRetryCount < 10) {
            return Math.min(1000 * 2 ** retryContext.previousRetryCount, 30000)
          }
          return 30000
        },
      })
      .configureLogging(LogLevel.Warning) // Уменьшаем уровень логирования для производительности
      .withServerTimeout(30000) // Таймаут сервера 30 секунд
      .build()
  }

  async connectScheduleHub(): Promise<HubConnection> {
    if (!(await isApiOnline())) {
      logger.warn('Schedule Hub: API offline, skip connect')
      // @ts-expect-error
      return null
    }
    // Если уже подключено или в процессе подключения, возвращаем существующее соединение
    if (this._scheduleConnection && (
      this._scheduleConnection.state === HubConnectionState.Connected ||
      this._scheduleConnection.state === HubConnectionState.Connecting
    )) {
      return this._scheduleConnection
    }

    // Если соединение существует, но не подключено, останавливаем его
    if (this._scheduleConnection) {
      try {
        await this._scheduleConnection.stop()
      } catch (error) {
        // Игнорируем ошибки при остановке
      }
    }

    this._scheduleConnection = this.createConnection('/hubs/schedule')

    this._scheduleConnection.onreconnecting(() => {
      logger.info('Schedule Hub: Reconnecting...')
    })

    this._scheduleConnection.onreconnected(() => {
      logger.info('Schedule Hub: Reconnected')
      // Переподписываемся при переподключении
      this.subscribeToSchedule()
    })

    this._scheduleConnection.onclose((error) => {
      logger.error('Schedule Hub: Connection closed', error)
    })

    try {
      await this._scheduleConnection.start()
      logger.info('Schedule Hub: Connected')
      await this.subscribeToSchedule()
    } catch (error: any) {
      logger.warn('Schedule Hub: Connection failed', error?.message || error)
    }

    return this._scheduleConnection
  }

  async connectNotificationHub(): Promise<HubConnection> {
    if (!(await isApiOnline())) {
      logger.warn('Notification Hub: API offline, skip connect')
      // @ts-expect-error
      return null
    }
    if (this._notificationConnection && (
      this._notificationConnection.state === HubConnectionState.Connected ||
      this._notificationConnection.state === HubConnectionState.Connecting
    )) {
      return this._notificationConnection
    }

    if (this._notificationConnection) {
      try {
        await this._notificationConnection.stop()
      } catch (error) {
      }
    }

    this._notificationConnection = this.createConnection('/hubs/notifications')

    this._notificationConnection.onreconnecting(() => {
      logger.info('Notification Hub: Reconnecting...')
    })

    this._notificationConnection.onreconnected(() => {
      logger.info('Notification Hub: Reconnected')
      this.subscribeToNotifications()
      this.subscribeToNotificationTypes(['staff', 'beds', 'all'])
      // Подписываемся на обновления справочников (кабинеты, оборудование)
      this.setupReferenceDataListeners()
    })

    this._notificationConnection.onclose((error) => {
      logger.error('Notification Hub: Connection closed', error)
    })

    try {
      await this._notificationConnection.start()
      logger.info('Notification Hub: Connected')
      await this.subscribeToNotifications()
      await this.subscribeToNotificationTypes(['staff', 'beds', 'all'])
      // Подписываемся на обновления справочников (кабинеты, оборудование)
      this.setupReferenceDataListeners()
    } catch (error: any) {
      logger.warn('Notification Hub: Connection failed', error?.message || error)
    }

    return this._notificationConnection
  }

  async connectStaffStatusHub(): Promise<HubConnection> {
    if (!(await isApiOnline())) {
      logger.warn('Staff Status Hub: API offline, skip connect')
      // @ts-expect-error
      return null
    }
    if (this._staffStatusConnection && (
      this._staffStatusConnection.state === HubConnectionState.Connected ||
      this._staffStatusConnection.state === HubConnectionState.Connecting
    )) {
      return this._staffStatusConnection
    }

    if (this._staffStatusConnection) {
      try {
        await this._staffStatusConnection.stop()
      } catch (error) {
      }
    }

    this._staffStatusConnection = this.createConnection('/hubs/staff-status')

    this._staffStatusConnection.on('StaffStatusChanged', (data: any) => {
      this.staffStatusCallbacks.forEach((callback) => {
        try {
          callback(data)
        } catch (error) {
          logger.error('Error in StaffStatusChanged callback:', error)
        }
      })
    })

    this._staffStatusConnection.onreconnecting(() => {
      logger.info('Staff Status Hub: Reconnecting...')
    })

    this._staffStatusConnection.onreconnected(() => {
      logger.info('Staff Status Hub: Reconnected')
    })

    this._staffStatusConnection.onclose((error) => {
      logger.error('Staff Status Hub: Connection closed', error)
    })

    try {
      await this._staffStatusConnection.start()
      logger.info('Staff Status Hub: Connected')
    } catch (error: any) {
      logger.warn('Staff Status Hub: Connection failed', error?.message || error)
    }

    return this._staffStatusConnection
  }

  async subscribeToSchedule(date?: Date): Promise<void> {
    if (this._scheduleConnection?.state === HubConnectionState.Connected) {
      await this._scheduleConnection.invoke('SubscribeToSchedule', date)
    }
  }

  async subscribeToStaffSchedule(staffId: string): Promise<void> {
    if (this._scheduleConnection?.state === HubConnectionState.Connected) {
      await this._scheduleConnection.invoke('SubscribeToStaffSchedule', staffId)
    }
  }

  async subscribeToPatientSchedule(patientId: string): Promise<void> {
    if (this._scheduleConnection?.state === HubConnectionState.Connected) {
      await this._scheduleConnection.invoke('SubscribeToPatientSchedule', patientId)
    }
  }

  async subscribeToConflicts(): Promise<void> {
    if (this._scheduleConnection?.state === HubConnectionState.Connected) {
      await this._scheduleConnection.invoke('SubscribeToConflicts')
    }
  }

  async subscribeToNotifications(): Promise<void> {
    if (this._notificationConnection?.state === HubConnectionState.Connected) {
      await this._notificationConnection.invoke('SubscribeToNotifications')
    }
  }

  async subscribeToNotificationTypes(types: string[]): Promise<void> {
    if (this._notificationConnection?.state === HubConnectionState.Connected) {
      await this._notificationConnection.invoke('SubscribeToNotificationTypes', types)
    }
  }

  // Schedule Hub event handlers
  onScheduleUpdated(callback: (data: any) => void): void {
    this._scheduleConnection?.on('ScheduleUpdated', callback)
  }

  onAppointmentCreated(callback: (data: any) => void): void {
    this._scheduleConnection?.on('AppointmentCreated', callback)
  }

  onAppointmentUpdated(callback: (data: any) => void): void {
    this._scheduleConnection?.on('AppointmentUpdated', callback)
  }

  onAppointmentCancelled(callback: (data: any) => void): void {
    this._scheduleConnection?.on('AppointmentCancelled', callback)
  }

  onConflictDetected(callback: (data: any) => void): void {
    this._scheduleConnection?.on('ConflictDetected', callback)
  }

  onCommitteeAppointmentScheduled(callback: (data: any) => void): void {
    // Метод вызывается через schedule hub
    this._scheduleConnection?.on('CommitteeAppointmentScheduled', callback)
  }

  // Notification Hub event handlers
  onNotificationReceived(callback: (notification: any) => void): void {
    this._notificationConnection?.on('ReceiveNotification', callback)
  }

  // Staff Status Hub event handlers
  onStaffStatusChanged(callback: (data: any) => void): void {
    // Добавляем колбэк в набор
    this.staffStatusCallbacks.add(callback)
    
    // Если соединение уже установлено, также регистрируем напрямую (для совместимости)
    if (this._staffStatusConnection?.state === HubConnectionState.Connected) {
      this._staffStatusConnection.on('StaffStatusChanged', callback)
    }
  }
  
  // Удаление колбэка (для cleanup)
  offStaffStatusChanged(callback: (data: any) => void): void {
    this.staffStatusCallbacks.delete(callback)
  }

  async updateStaffStatus(status: string): Promise<void> {
    if (this._staffStatusConnection?.state === HubConnectionState.Connected) {
      await this._staffStatusConnection.invoke('UpdateStatus', status)
    }
  }

  async connectMessagesHub(): Promise<HubConnection> {
    if (!(await isApiOnline())) {
      logger.warn('Messages Hub: API offline, skip connect')
      // @ts-expect-error
      return null
    }
    if (this._messagesConnection && (
      this._messagesConnection.state === HubConnectionState.Connected ||
      this._messagesConnection.state === HubConnectionState.Connecting
    )) {
      return this._messagesConnection
    }

    if (this._messagesConnection) {
      try {
        await this._messagesConnection.stop()
      } catch (error) {
      }
    }

    this._messagesConnection = this.createConnection('/hubs/messages')

    this._messagesConnection.onreconnecting(() => {
      logger.info('Messages Hub: Reconnecting...')
    })

    this._messagesConnection.onreconnected(() => {
      logger.info('Messages Hub: Reconnected')
    })

    this._messagesConnection.onclose((error) => {
      logger.error('Messages Hub: Connection closed', error)
    })

    try {
      await this._messagesConnection.start()
      logger.info('Messages Hub: Connected')
    } catch (error: any) {
      logger.warn('Messages Hub: Connection failed', error?.message || error)
    }

    return this._messagesConnection
  }

  // Методы для работы с мессенджером
  async startTyping(conversationId: string): Promise<void> {
    if (this._messagesConnection?.state === HubConnectionState.Connected) {
      await this._messagesConnection.invoke('StartTyping', conversationId)
    }
  }

  async stopTyping(conversationId: string): Promise<void> {
    if (this._messagesConnection?.state === HubConnectionState.Connected) {
      await this._messagesConnection.invoke('StopTyping', conversationId)
    }
  }

  async markMessageAsRead(conversationId: string, messageId: string): Promise<void> {
    if (this._messagesConnection?.state === HubConnectionState.Connected) {
      await this._messagesConnection.invoke('MarkMessageAsRead', conversationId, messageId)
    }
  }

  // Обработчики событий для мессенджера
  onUserTyping(callback: (data: { conversationId: string; userId: string; isTyping: boolean }) => void): void {
    this._messagesConnection?.on('UserTyping', callback)
  }

  onMessageRead(callback: (data: { conversationId: string; messageId: string; userId: string; readAt: Date }) => void): void {
    this._messagesConnection?.on('MessageRead', callback)
  }

  offUserTyping(callback: (data: any) => void): void {
    this._messagesConnection?.off('UserTyping', callback)
  }

  offMessageRead(callback: (data: any) => void): void {
    this._messagesConnection?.off('MessageRead', callback)
  }

  // Обработчики событий для справочников (кабинеты, оборудование)
  private setupReferenceDataListeners(): void {
    if (!this._notificationConnection) return

    // Обработчики для кабинетов
    this._notificationConnection.on('RoomCreated', (data: any) => {
      logger.info('[SignalR] RoomCreated:', data)
      window.dispatchEvent(new CustomEvent('room-created', { detail: data }))
    })

    this._notificationConnection.on('RoomUpdated', (data: any) => {
      logger.info('[SignalR] RoomUpdated:', data)
      window.dispatchEvent(new CustomEvent('room-updated', { detail: data }))
    })

    this._notificationConnection.on('RoomDeleted', (data: any) => {
      logger.info('[SignalR] RoomDeleted:', data)
      window.dispatchEvent(new CustomEvent('room-deleted', { detail: data }))
    })
  }

  // Методы для подписки на события справочников
  onRoomCreated(callback: (data: { id: string; name: string; number?: string; building?: string; floor?: string }) => void): void {
    const handler = (event: Event) => {
      const customEvent = event as CustomEvent
      callback(customEvent.detail)
    }
    window.addEventListener('room-created', handler)
  }

  onRoomUpdated(callback: (data: { id: string; name: string; number?: string; building?: string; floor?: string }) => void): void {
    const handler = (event: Event) => {
      const customEvent = event as CustomEvent
      callback(customEvent.detail)
    }
    window.addEventListener('room-updated', handler)
  }

  onRoomDeleted(callback: (data: { id: string }) => void): void {
    const handler = (event: Event) => {
      const customEvent = event as CustomEvent
      callback(customEvent.detail)
    }
    window.addEventListener('room-deleted', handler)
  }

  async connectDocumentCollaborationHub(): Promise<HubConnection> {
    if (!(await isApiOnline())) {
      logger.warn('Document Collaboration Hub: API offline, skip connect')
      // @ts-expect-error
      return null
    }

    if (
      this._documentCollaborationConnection &&
      (this._documentCollaborationConnection.state === HubConnectionState.Connected ||
        this._documentCollaborationConnection.state === HubConnectionState.Connecting)
    ) {
      return this._documentCollaborationConnection
    }

    if (this._documentCollaborationConnection) {
      try {
        await this._documentCollaborationConnection.stop()
      } catch (error) {
        // Игнорируем ошибки при остановке
      }
    }

    this._documentCollaborationConnection = this.createConnection('/hubs/document-collaboration')

    this._documentCollaborationConnection.onreconnecting(() => {
      logger.info('Document Collaboration Hub: Reconnecting...')
    })

    this._documentCollaborationConnection.onreconnected(() => {
      logger.info('Document Collaboration Hub: Reconnected')
    })

    this._documentCollaborationConnection.onclose((error) => {
      logger.error('Document Collaboration Hub: Connection closed', error)
    })

    try {
      await this._documentCollaborationConnection.start()
      logger.info('Document Collaboration Hub: Connected')
    } catch (error: any) {
      logger.warn('Document Collaboration Hub: Connection failed', error?.message || error)
    }

    return this._documentCollaborationConnection
  }

  async disconnectAll(): Promise<void> {
    const promises: Promise<void>[] = []

    if (this._scheduleConnection?.state === HubConnectionState.Connected) {
      promises.push(this._scheduleConnection.stop())
    }

    if (this._notificationConnection?.state === HubConnectionState.Connected) {
      promises.push(this._notificationConnection.stop())
    }

    if (this._staffStatusConnection?.state === HubConnectionState.Connected) {
      promises.push(this._staffStatusConnection.stop())
    }

    if (this._messagesConnection?.state === HubConnectionState.Connected) {
      promises.push(this._messagesConnection.stop())
    }

    if (this._documentCollaborationConnection?.state === HubConnectionState.Connected) {
      promises.push(this._documentCollaborationConnection.stop())
    }

    await Promise.all(promises)

    this._scheduleConnection = null
    this._notificationConnection = null
    this._staffStatusConnection = null
    this._messagesConnection = null
    this._documentCollaborationConnection = null
    
    // Очищаем колбэки при отключении
    this.staffStatusCallbacks.clear()
  }
}

export const signalRService = new SignalRService()

