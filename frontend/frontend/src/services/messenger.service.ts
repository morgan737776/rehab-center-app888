import { api } from './api'

export enum ConversationType {
  Private = 1,
  Group = 2,
}

export enum MessageType {
  Text = 1,
  File = 2,
  Image = 3,
  System = 4,
}

export enum ParticipantRole {
  Member = 1,
  Admin = 2,
}

export interface Conversation {
  id: string
  name: string
  type: ConversationType
  description?: string
  avatarUrl?: string
  isBroadcast: boolean
  lastMessageAt?: string
  lastMessagePreview?: string
  createdBy: {
    id: string
    name: string
    email: string
  }
  participants: Array<{
    userId: string
    userName: string
    email: string
    role: ParticipantRole
    unreadCount: number
    lastReadAt?: string
  }>
  unreadCount: number
}

export interface Message {
  id: string
  content: string
  type: MessageType
  fileUrl?: string
  fileName?: string
  fileSize?: number
  mimeType?: string
  sentAt: string
  isEdited: boolean
  editedAt?: string
  isDeleted: boolean
  sender: {
    id: string
    name: string
    email: string
  }
  replyTo?: {
    id: string
    content: string
    senderName: string
  }
  readBy?: Array<{
    userId: string
    readAt: string
  }>
  reactions?: Array<{
    emoji: string
    count: number
    userIds: string[]
  }>
}

export interface CreatePrivateConversationDto {
  userId: string
}

export interface CreateGroupConversationDto {
  name: string
  description?: string
  participantIds: string[]
}

export interface UpdateConversationDto {
  name?: string
  description?: string
}

export interface SendMessageDto {
  content: string
  type?: MessageType
  fileUrl?: string
  fileName?: string
  fileSize?: number
  mimeType?: string
  replyToMessageId?: string
}

export interface BroadcastDto {
  subject: string
  message: string
}

export interface BroadcastToUsersDto {
  userIds: string[]
  subject: string
  message: string
}

export const messengerService = {
  // Conversations
  async getConversations(): Promise<Conversation[]> {
    const response = await api.get<Conversation[]>('/messages/conversations')
    return response.data
  },

  async getConversation(id: string): Promise<Conversation> {
    const response = await api.get<Conversation>(`/messages/conversations/${id}`)
    return response.data
  },

  async createPrivateConversation(dto: CreatePrivateConversationDto): Promise<Conversation> {
    const response = await api.post<Conversation>('/messages/conversations/private', dto)
    return response.data
  },

  async createGroupConversation(dto: CreateGroupConversationDto): Promise<Conversation> {
    const response = await api.post<Conversation>('/messages/conversations/group', dto)
    return response.data
  },

  async updateConversation(id: string, dto: UpdateConversationDto): Promise<void> {
    await api.put(`/messages/conversations/${id}`, dto)
  },

  async addParticipants(id: string, userIds: string[]): Promise<void> {
    await api.post(`/messages/conversations/${id}/participants`, { userIds })
  },

  async removeParticipant(id: string, userId: string): Promise<void> {
    await api.delete(`/messages/conversations/${id}/participants/${userId}`)
  },

  async markConversationAsRead(id: string): Promise<void> {
    await api.post(`/messages/conversations/${id}/read`)
  },

  async getUnreadCount(id: string): Promise<number> {
    const response = await api.get<{ unreadCount: number }>(`/messages/conversations/${id}/unread`)
    return response.data.unreadCount
  },

  // Messages
  async getMessages(conversationId: string, skip = 0, take = 50): Promise<Message[]> {
    const response = await api.get<Message[]>(
      `/messages/conversations/${conversationId}/messages`,
      { params: { skip, take } }
    )
    return response.data
  },

  async uploadFile(file: File): Promise<{ fileUrl: string; fileName: string; fileSize: number; mimeType: string; messageType: string }> {
    const formData = new FormData()
    formData.append('file', file)
    // Axios автоматически установит правильный Content-Type для FormData
    const response = await api.post<{ fileUrl: string; fileName: string; fileSize: number; mimeType: string; messageType: string }>(
      '/messages/upload-file',
      formData
    )
    return response.data
  },

  async sendMessage(conversationId: string, dto: SendMessageDto, file?: File): Promise<Message> {
    console.log('[messengerService.sendMessage] Начало отправки:', { conversationId, hasFile: !!file, fileName: file?.name, fileSize: file?.size, content: dto.content })
    
    const formData = new FormData()
    formData.append('content', dto.content || '')
    
    if (file) {
      // Отправка с файлом через FormData
      console.log('[messengerService.sendMessage] Добавляю файл:', { name: file.name, size: file.size, type: file.type })
      if (dto.type) formData.append('type', dto.type.toString())
      formData.append('file', file)
      if (dto.replyToMessageId) formData.append('replyToMessageId', dto.replyToMessageId)
    } else if (dto.fileUrl) {
      // Файл уже загружен, отправляем ссылку через FormData
      if (dto.type) formData.append('typeStr', MessageType[dto.type])
      formData.append('fileUrl', dto.fileUrl)
      if (dto.fileName) formData.append('fileName', dto.fileName)
      if (dto.fileSize) formData.append('fileSize', dto.fileSize.toString())
      if (dto.mimeType) formData.append('mimeType', dto.mimeType)
      if (dto.replyToMessageId) formData.append('replyToMessageId', dto.replyToMessageId)
    } else {
      // Обычное текстовое сообщение
      if (dto.replyToMessageId) formData.append('replyToMessageId', dto.replyToMessageId)
    }
    
    // Используем fetch напрямую для FormData, чтобы избежать проблем с axios и Content-Type
    const token = localStorage.getItem('accessToken')
    // Используем относительный путь для прокси Vite
    const API_URL = import.meta.env.VITE_API_URL || '/api'
    const url = `${API_URL}/messages/conversations/${conversationId}/messages`
    
    console.log('[messengerService.sendMessage] Отправка запроса:', { url, hasToken: !!token, formDataKeys: Array.from(formData.keys()) })
    
    // Создаем Headers объект без Content-Type - браузер установит его автоматически
    const headers = new Headers()
    if (token) {
      headers.append('Authorization', `Bearer ${token}`)
    }
    // Явно НЕ добавляем Content-Type - fetch автоматически установит multipart/form-data с boundary
    
    try {
      const response = await fetch(url, {
        method: 'POST',
        headers: headers,
        credentials: 'include',
        body: formData,
      })
      
      console.log('[messengerService.sendMessage] Ответ получен:', { status: response.status, statusText: response.statusText, ok: response.ok })
      
      if (!response.ok) {
        let errorMessage = `HTTP ${response.status}: ${response.statusText}`
        try {
          const errorData = await response.json()
          errorMessage = errorData.message || errorData.error || errorMessage
          console.error('[messengerService.sendMessage] Backend error:', errorData)
        } catch (e) {
          const text = await response.text().catch(() => '')
          if (text) {
            console.error('[messengerService.sendMessage] Backend error text:', text)
            errorMessage = text
          }
        }
        throw new Error(errorMessage)
      }
      
      const result = await response.json()
      console.log('[messengerService.sendMessage] Сообщение успешно отправлено:', result)
      return result
    } catch (error: any) {
      console.error('[messengerService.sendMessage] Ошибка fetch:', error)
      throw error
    }
  },

  async editMessage(messageId: string, content: string): Promise<void> {
    await api.put(`/messages/messages/${messageId}`, { content })
  },

  async deleteMessage(messageId: string): Promise<void> {
    await api.delete(`/messages/messages/${messageId}`)
  },

  async markMessageAsRead(messageId: string): Promise<void> {
    await api.post(`/messages/messages/${messageId}/read`)
  },

  // Broadcast (Admin only)
  async broadcastToAll(dto: BroadcastDto): Promise<{ conversationId: string }> {
    const response = await api.post<{ conversationId: string }>('/broadcast/all', dto)
    return response.data
  },

  async broadcastToRole(role: string, dto: BroadcastDto): Promise<{ conversationId: string }> {
    const response = await api.post<{ conversationId: string }>(`/broadcast/role/${role}`, dto)
    return response.data
  },

  async broadcastToUsers(dto: BroadcastToUsersDto): Promise<{ conversationId: string }> {
    const response = await api.post<{ conversationId: string }>('/broadcast/users', dto)
    return response.data
  },

  // Export functions
  async exportConversationJson(conversationId: string): Promise<Blob> {
    const response = await api.get(`/messages/conversations/${conversationId}/export/json`, {
      responseType: 'blob',
    })
    return response.data
  },

  async exportConversationCsv(conversationId: string): Promise<Blob> {
    const response = await api.get(`/messages/conversations/${conversationId}/export/csv`, {
      responseType: 'blob',
    })
    return response.data
  },

  async exportConversationFiles(conversationId: string): Promise<Blob> {
    const response = await api.get(`/messages/conversations/${conversationId}/export/files`, {
      responseType: 'blob',
    })
    return response.data
  },

  async getAllMessages(conversationId: string): Promise<any> {
    const response = await api.get(`/messages/conversations/${conversationId}/messages/all`)
    return response.data
  },

  // Message Reactions
  async addReaction(messageId: string, emoji: string): Promise<void> {
    await api.post(`/messages/messages/${messageId}/reactions`, { emoji })
  },

  async removeReaction(messageId: string, emoji: string): Promise<void> {
    await api.delete(`/messages/messages/${messageId}/reactions/${encodeURIComponent(emoji)}`)
  },

  async getReactions(messageId: string): Promise<Array<{
    emoji: string
    count: number
    userIds: string[]
  }>> {
    const response = await api.get(`/messages/messages/${messageId}/reactions`)
    return response.data
  },
}

