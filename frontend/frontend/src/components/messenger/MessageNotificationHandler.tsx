import { useEffect, useState } from 'react'
import { HubConnectionState } from '@microsoft/signalr'
import { signalRService } from '@/services/signalr.service'
import { IncomingMessageToast } from './IncomingMessageToast'
import { useAuthStore } from '@/stores/authStore'
import { logger } from '@/utils/logger'

interface MessageData {
  id: string
  content: string
  senderId: string
  senderName: string
  senderAvatar?: string
  conversationId: string
}

/**
 * Глобальный обработчик входящих сообщений
 * Показывает всплывающие уведомления независимо от текущей страницы
 * Исключения: сообщения от себя, сообщения в активной беседе на странице сообщений
 */
export const MessageNotificationHandler = () => {
  const { user } = useAuthStore()
  const [incomingMessage, setIncomingMessage] = useState<MessageData | null>(null)
  const [isOpen, setIsOpen] = useState(false)

  useEffect(() => {
    if (!user?.id) {
      logger.info('[MessageNotificationHandler] No user ID, skipping setup')
      return
    }

    let connection: any = null
    let handleNewMessage: ((data: any) => void) | null = null

    const setupNotifications = async () => {
      try {
        // Подключаемся к SignalR, если еще не подключены
        connection = await signalRService.connectMessagesHub()
        
        if (!connection) {
          logger.warn('[MessageNotificationHandler] SignalR connection is not available')
          return
        }

        logger.info('[MessageNotificationHandler] Setting up message notifications, connection state:', connection.state)

        // Обработчик для события NewMessage
        handleNewMessage = (data: any) => {
          logger.info('[MessageNotificationHandler] Received NewMessage event:', data)
          
          const messageId = data.Id || data.id
          const conversationId = data.ConversationId || data.conversationId
          const senderId = data.Sender?.Id || data.sender?.id || data.SenderId || data.senderId
          const senderName = data.Sender?.Name || data.sender?.name || data.SenderName || data.senderName || 'Неизвестный'
          const senderAvatar = data.Sender?.AvatarUrl || data.sender?.avatarUrl || data.SenderAvatar || data.senderAvatar
          const content = data.Content || data.content || ''

          // Получаем текущее состояние location внутри обработчика (актуальное на момент получения сообщения)
          const currentPath = window.location.pathname
          const currentSearch = window.location.search
          const isOnMessagesPage = currentPath.startsWith('/messages')
          const searchParams = new URLSearchParams(currentSearch)
          const currentConversationId = searchParams.get('conversation')

          logger.info('[MessageNotificationHandler] Parsed message:', {
            messageId,
            conversationId,
            senderId,
            senderName,
            currentUserId: user?.id,
            isOnMessagesPage,
            currentConversationId,
            currentPath,
          })

          // Не показываем уведомление ТОЛЬКО если:
          // 1. Это сообщение от нас самих
          if (senderId === user?.id) {
            logger.info('[MessageNotificationHandler] Message from self, ignoring')
            return
          }

          // 2. Мы на странице сообщений И это текущая активная беседа (пользователь уже видит сообщение)
          if (isOnMessagesPage && conversationId === currentConversationId) {
            logger.info('[MessageNotificationHandler] On messages page and in current conversation, ignoring (user already sees the message)')
            return
          }

          // Во всех остальных случаях показываем уведомление
          logger.info('[MessageNotificationHandler] Showing notification for message:', messageId, {
            reason: isOnMessagesPage 
              ? 'Different conversation or not in conversation view' 
              : 'Not on messages page'
          })

          // Показываем уведомление
          setIncomingMessage({
            id: messageId,
            content,
            senderId,
            senderName,
            senderAvatar,
            conversationId,
          })
          setIsOpen(true)
        }

        // Подписываемся на событие NewMessage
        // SignalR позволяет подписаться даже если соединение еще не установлено
        // Обработчик будет вызван после подключения
        if (handleNewMessage) {
          connection.on('NewMessage', handleNewMessage)
          logger.info('[MessageNotificationHandler] Registered NewMessage handler, connection state:', connection.state)
        }

        // Также подписываемся на альтернативное название события (если используется)
        connection.on('ReceiveMessage', handleNewMessage)
        logger.info('[MessageNotificationHandler] Also registered ReceiveMessage handler')
      } catch (error) {
        logger.error('[MessageNotificationHandler] Failed to setup message notifications:', error)
      }
    }

    setupNotifications()
    
    // Cleanup функция
    return () => {
      logger.info('[MessageNotificationHandler] Cleaning up message notifications')
      if (connection && handleNewMessage) {
        connection.off('NewMessage', handleNewMessage)
        connection.off('ReceiveMessage', handleNewMessage)
      }
    }
  }, [user?.id]) // Убираем location из зависимостей, так как проверяем его внутри обработчика

  const handleClose = () => {
    setIsOpen(false)
    // Очищаем сообщение через небольшую задержку для плавной анимации
    setTimeout(() => {
      setIncomingMessage(null)
    }, 300)
  }

  const handleReply = () => {
    // Навигация будет выполнена в IncomingMessageToast
  }

  if (!incomingMessage) return null

  return (
    <IncomingMessageToast
      open={isOpen}
      message={incomingMessage}
      onClose={handleClose}
      onReply={handleReply}
    />
  )
}

