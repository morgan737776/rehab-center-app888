/**
 * ⭐ WebSocket для «живого» общения (Document Collaboration v4.1)
 * Hook для совместной работы над клиническими документами в реальном времени
 */

import { useEffect, useRef, useState, useCallback } from 'react'
import { HubConnectionState } from '@microsoft/signalr'
import { signalRService } from '@/services/signalr.service'
import { useAuthStore } from '@/stores/authStore'

export interface Collaborator {
  userId: string
  userName: string
  staffId?: string
  joinedAt: Date
}

export interface DocumentLock {
  documentId: string
  lockedBy: string
  lockedByUserName: string
  lockedAt: Date
}

export interface UseDocumentCollaborationOptions {
  documentId: string | null
  autoJoin?: boolean
  onCollaboratorJoined?: (collaborator: Collaborator) => void
  onCollaboratorLeft?: (userId: string) => void
  onDocumentLocked?: (lock: DocumentLock) => void
  onDocumentUnlocked?: (documentId: string) => void
  onDocumentChanged?: (change: any, changedBy: string) => void
  onCursorPositionChanged?: (cursorPosition: any, userId: string) => void
  onError?: (error: string) => void
}

export const useDocumentCollaboration = (options: UseDocumentCollaborationOptions) => {
  const {
    documentId,
    autoJoin = true,
    onCollaboratorJoined,
    onCollaboratorLeft,
    onDocumentLocked,
    onDocumentUnlocked,
    onDocumentChanged,
    onCursorPositionChanged,
    onError,
  } = options

  const { isAuthenticated } = useAuthStore()
  const [isConnected, setIsConnected] = useState(false)
  const [collaborators, setCollaborators] = useState<Collaborator[]>([])
  const [documentLock, setDocumentLock] = useState<DocumentLock | null>(null)
  const [hasLock, setHasLock] = useState(false)
  const connectionRef = useRef(false)
  const handlersRef = useRef<Array<() => void>>([])

  // Подключение к Document Collaboration Hub
  useEffect(() => {
    if (!isAuthenticated) {
      if (connectionRef.current) {
        signalRService.disconnectAll()
        connectionRef.current = false
      }
      setIsConnected(false)
      return
    }

    let mounted = true

    const connect = async () => {
      try {
        const connection = await signalRService.connectDocumentCollaborationHub()

        if (!mounted || !connection) return

        connectionRef.current = true
        setIsConnected(connection.state === HubConnectionState.Connected)

        // Обработчики событий
        const collaboratorJoinedHandler = (data: {
          userId: string
          userName: string
          staffId?: string
          timestamp: string
        }) => {
          const collaborator: Collaborator = {
            userId: data.userId,
            userName: data.userName,
            staffId: data.staffId,
            joinedAt: new Date(data.timestamp),
          }
          setCollaborators((prev) => {
            if (prev.some((c) => c.userId === collaborator.userId)) {
              return prev
            }
            return [...prev, collaborator]
          })
          onCollaboratorJoined?.(collaborator)
        }

        const collaboratorLeftHandler = (data: { userId: string; timestamp: string }) => {
          setCollaborators((prev) => prev.filter((c) => c.userId !== data.userId))
          onCollaboratorLeft?.(data.userId)
        }

        const documentLockedHandler = (data: {
          documentId: string
          lockedBy: string
          lockedByUserName: string
          lockedAt: string
        }) => {
          const lock: DocumentLock = {
            documentId: data.documentId,
            lockedBy: data.lockedBy,
            lockedByUserName: data.lockedByUserName,
            lockedAt: new Date(data.lockedAt),
          }
          setDocumentLock(lock)
          onDocumentLocked?.(lock)
        }

        const documentUnlockedHandler = (data: { documentId: string; releasedBy: string; timestamp: string }) => {
          setDocumentLock(null)
          setHasLock(false)
          onDocumentUnlocked?.(data.documentId)
        }

        const documentChangedHandler = (data: {
          documentId: string
          change: any
          changedBy: string
          timestamp: string
        }) => {
          onDocumentChanged?.(data.change, data.changedBy)
        }

        const cursorPositionChangedHandler = (data: {
          documentId: string
          cursorPosition: any
          userId: string
          timestamp: string
        }) => {
          onCursorPositionChanged?.(data.cursorPosition, data.userId)
        }

        const collaboratorsListHandler = (data: Collaborator[]) => {
          setCollaborators(data.map((c) => ({ ...c, joinedAt: new Date(c.joinedAt) })))
        }

        const lockAcquisitionFailedHandler = (data: {
          documentId: string
          reason: string
          lockedBy?: string
          lockedByUserName?: string
          lockedAt?: string
        }) => {
          onError?.(data.reason)
        }

        const errorHandler = (error: string) => {
          onError?.(error)
        }

        // Подписываемся на события
        connection.on('CollaboratorJoined', collaboratorJoinedHandler)
        connection.on('CollaboratorLeft', collaboratorLeftHandler)
        connection.on('DocumentLocked', documentLockedHandler)
        connection.on('DocumentUnlocked', documentUnlockedHandler)
        connection.on('DocumentChanged', documentChangedHandler)
        connection.on('CursorPositionChanged', cursorPositionChangedHandler)
        connection.on('CollaboratorsList', collaboratorsListHandler)
        connection.on('LockAcquisitionFailed', lockAcquisitionFailedHandler)
        connection.on('Error', errorHandler)

        // Сохраняем ссылки для очистки
        handlersRef.current = [
          () => connection.off('CollaboratorJoined', collaboratorJoinedHandler),
          () => connection.off('CollaboratorLeft', collaboratorLeftHandler),
          () => connection.off('DocumentLocked', documentLockedHandler),
          () => connection.off('DocumentUnlocked', documentUnlockedHandler),
          () => connection.off('DocumentChanged', documentChangedHandler),
          () => connection.off('CursorPositionChanged', cursorPositionChangedHandler),
          () => connection.off('CollaboratorsList', collaboratorsListHandler),
          () => connection.off('LockAcquisitionFailed', lockAcquisitionFailedHandler),
          () => connection.off('Error', errorHandler),
        ]

        // Отслеживаем изменения состояния подключения
        connection.onreconnecting(() => {
          setIsConnected(false)
        })

        connection.onreconnected(() => {
          setIsConnected(true)
          // Переподключаемся к документу при переподключении
          if (documentId && autoJoin) {
            joinDocument(documentId)
          }
        })

        connection.onclose(() => {
          setIsConnected(false)
        })
      } catch (error) {
        console.error('Failed to connect Document Collaboration Hub:', error)
        if (mounted) {
          connectionRef.current = false
          setIsConnected(false)
        }
      }
    }

    connect()

    return () => {
      mounted = false
      // Отписываемся от событий
      handlersRef.current.forEach((unsubscribe) => unsubscribe())
      handlersRef.current = []
    }
  }, [isAuthenticated])

  // Присоединение к документу
  const joinDocument = useCallback(
    async (docId: string) => {
      const connection = signalRService.documentCollaborationConnection
      if (connection?.state === HubConnectionState.Connected) {
        try {
          await connection.invoke('JoinDocument', docId)
        } catch (error) {
          console.error('Failed to join document:', error)
          onError?.('Не удалось присоединиться к документу')
        }
      }
    },
    [onError]
  )

  // Покидание документа
  const leaveDocument = useCallback(
    async (docId: string) => {
      const connection = signalRService.documentCollaborationConnection
      if (connection?.state === HubConnectionState.Connected) {
        try {
          await connection.invoke('LeaveDocument', docId)
          setCollaborators([])
          setDocumentLock(null)
          setHasLock(false)
        } catch (error) {
          console.error('Failed to leave document:', error)
        }
      }
    },
    []
  )

  // Приобретение блокировки
  const acquireLock = useCallback(
    async (docId: string, timeoutMinutes: number = 30) => {
      const connection = signalRService.documentCollaborationConnection
      if (connection?.state === HubConnectionState.Connected) {
        try {
          await connection.invoke('AcquireLock', docId, timeoutMinutes)
          setHasLock(true)
        } catch (error) {
          console.error('Failed to acquire lock:', error)
          onError?.('Не удалось заблокировать документ')
        }
      }
    },
    [onError]
  )

  // Освобождение блокировки
  const releaseLock = useCallback(
    async (docId: string) => {
      const connection = signalRService.documentCollaborationConnection
      if (connection?.state === HubConnectionState.Connected) {
        try {
          await connection.invoke('ReleaseLock', docId)
          setHasLock(false)
        } catch (error) {
          console.error('Failed to release lock:', error)
        }
      }
    },
    []
  )

  // Отправка изменений
  const sendDocumentChange = useCallback(
    async (docId: string, change: any) => {
      const connection = signalRService.documentCollaborationConnection
      if (connection?.state === HubConnectionState.Connected) {
        try {
          await connection.invoke('SendDocumentChange', docId, change)
        } catch (error) {
          console.error('Failed to send document change:', error)
        }
      }
    },
    []
  )

  // Отправка позиции курсора
  const sendCursorPosition = useCallback(
    async (docId: string, cursorPosition: any) => {
      const connection = signalRService.documentCollaborationConnection
      if (connection?.state === HubConnectionState.Connected) {
        try {
          await connection.invoke('SendCursorPosition', docId, cursorPosition)
        } catch (error) {
          console.error('Failed to send cursor position:', error)
        }
      }
    },
    []
  )

  // Получение списка коллабораторов
  const getCollaborators = useCallback(async (docId: string) => {
    const connection = signalRService.documentCollaborationConnection
    if (connection?.state === HubConnectionState.Connected) {
      try {
        await connection.invoke('GetCollaborators', docId)
      } catch (error) {
        console.error('Failed to get collaborators:', error)
      }
    }
  }, [])

  // Автоматическое присоединение к документу при изменении documentId
  useEffect(() => {
    if (autoJoin && documentId && isConnected) {
      joinDocument(documentId)
    }

    return () => {
      if (documentId) {
        leaveDocument(documentId)
      }
    }
  }, [documentId, autoJoin, isConnected, joinDocument, leaveDocument])

  return {
    isConnected,
    collaborators,
    documentLock,
    hasLock,
    joinDocument,
    leaveDocument,
    acquireLock,
    releaseLock,
    sendDocumentChange,
    sendCursorPosition,
    getCollaborators,
  }
}

