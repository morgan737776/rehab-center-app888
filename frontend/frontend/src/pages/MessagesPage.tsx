import { useState, useEffect, useRef, useMemo, useCallback } from 'react'
import {
  Box,
  Typography,
  Paper,
  Grid,
  List,
  ListItem,
  ListItemAvatar,
  ListItemText,
  Avatar,
  TextField,
  IconButton,
  InputAdornment,
  Badge,
  Divider,
  Chip,
  Stack,
  Button,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Autocomplete,
  Tooltip,
  Menu,
  MenuItem,
  CircularProgress,
} from '@mui/material'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { format, formatDistanceToNow } from 'date-fns'
import { ru } from 'date-fns/locale'
import {
  messengerService,
  Conversation,
  Message,
  ConversationType,
  MessageType,
  CreatePrivateConversationDto,
  CreateGroupConversationDto,
  SendMessageDto,
} from '@/services/messenger.service'
import { signalRService } from '@/services/signalr.service'
import { staffService } from '@/services/staff.service'
import { LoadingSpinner } from '@/components/common/LoadingSpinner'
import { useAuthStore } from '@/stores/authStore'
import { api } from '@/services/api'
import SendIcon from '@mui/icons-material/Send'
import AddIcon from '@mui/icons-material/Add'
import GroupAddIcon from '@mui/icons-material/GroupAdd'
import SearchIcon from '@mui/icons-material/Search'
import MoreVertIcon from '@mui/icons-material/MoreVert'
import PersonIcon from '@mui/icons-material/Person'
import GroupIcon from '@mui/icons-material/Group'
import AnnouncementIcon from '@mui/icons-material/Announcement'
import EditIcon from '@mui/icons-material/Edit'
import DeleteIcon from '@mui/icons-material/Delete'
import AttachFileIcon from '@mui/icons-material/AttachFile'
import ReplyIcon from '@mui/icons-material/Reply'
import InsertPhotoIcon from '@mui/icons-material/InsertPhoto'
import CancelIcon from '@mui/icons-material/Cancel'
import DownloadIcon from '@mui/icons-material/Download'
import ArchiveIcon from '@mui/icons-material/Archive'
import ImageIcon from '@mui/icons-material/Image'
import PictureAsPdfIcon from '@mui/icons-material/PictureAsPdf'
import DescriptionIcon from '@mui/icons-material/Description'
import CheckCircleIcon from '@mui/icons-material/CheckCircle'
import { EnhancedEmojiPicker } from '@/components/messenger/EnhancedEmojiPicker'
import { MessageFormatter } from '@/components/messenger/MessageFormatter'
import { MessageReactions } from '@/components/messenger/MessageReactions'
import { MessageSearch } from '@/components/messenger/MessageSearch'
import { ImageGallery } from '@/components/messenger/ImageGallery'
import { LinkPreview } from '@/components/messenger/LinkPreview'
import { MentionsAutocomplete } from '@/components/messenger/MentionsAutocomplete'
import { AuthorizedImage } from '@/components/messenger/AuthorizedImage'
import { Snackbar, Alert } from '@mui/material'
import { useNavigate } from 'react-router-dom'
import { compressImage, shouldCompressImage, getOptimalCompressionOptions } from '@/utils/imageOptimization'

const MessagesPage = () => {
  const queryClient = useQueryClient()
  const { user } = useAuthStore()
  const currentUserId = user?.id
  const [selectedConversationId, setSelectedConversationId] = useState<string | null>(null)
  const [searchTerm, setSearchTerm] = useState('')
  const [messageText, setMessageText] = useState('')
  const [createGroupOpen, setCreateGroupOpen] = useState(false)
  const [createPrivateOpen, setCreatePrivateOpen] = useState(false)
  const [selectedUsers, setSelectedUsers] = useState<any[]>([])
  const [groupName, setGroupName] = useState('')
  const [groupDescription, setGroupDescription] = useState('')
  const [conversationMenuAnchor, setConversationMenuAnchor] = useState<null | HTMLElement>(null)
  const [conversationHeaderMenuAnchor, setConversationHeaderMenuAnchor] = useState<null | HTMLElement>(null)
  const [selectedConversationForMenu, setSelectedConversationForMenu] = useState<Conversation | null>(null)
  const [replyToMessage, setReplyToMessage] = useState<Message | null>(null)
  const [attachedFile, setAttachedFile] = useState<File | null>(null)
  const [filePreview, setFilePreview] = useState<string | null>(null)
  const [uploadProgress, setUploadProgress] = useState(0)
  const [snackbar, setSnackbar] = useState<{ open: boolean; message: string; conversationId?: string }>({
    open: false,
    message: '',
  })
  const [typingUsers, setTypingUsers] = useState<Set<string>>(new Set())
  const typingTimeoutRef = useRef<Map<string, NodeJS.Timeout>>(new Map())
  const fileInputRef = useRef<HTMLInputElement>(null)
  const messagesEndRef = useRef<HTMLDivElement>(null)
  const messagesContainerRef = useRef<HTMLDivElement>(null)
  const navigate = useNavigate()
  const [showSearch, setShowSearch] = useState(false)
  const [selectedImageIndex, setSelectedImageIndex] = useState<number | null>(null)
  const [messageReactions, setMessageReactions] = useState<Record<string, Array<{ emoji: string; count: number; userIds: string[] }>>>({})
  const [editingMessageId, setEditingMessageId] = useState<string | null>(null)
  const [editMessageText, setEditMessageText] = useState('')

  // Загружаем беседы
  const { data: conversations = [], isLoading: conversationsLoading } = useQuery({
    queryKey: ['conversations'],
    queryFn: () => messengerService.getConversations(),
  })

  // Загружаем выбранную беседу
  const { data: selectedConversation, isLoading: conversationLoading } = useQuery({
    queryKey: ['conversation', selectedConversationId],
    queryFn: () => messengerService.getConversation(selectedConversationId!),
    enabled: !!selectedConversationId,
  })

  // Загружаем сообщения
  const { data: messages = [], isLoading: messagesLoading } = useQuery({
    queryKey: ['messages', selectedConversationId],
    queryFn: async () => {
      const msgs = await messengerService.getMessages(selectedConversationId!, 0, 100)
      console.log('[MessagesPage] Получены сообщения:', msgs)
      // Нормализуем поля (PascalCase -> camelCase если нужно)
      return msgs.map((msg: any) => {
        const normalized = {
          ...msg,
          fileUrl: msg.fileUrl || msg.FileUrl || null,
          fileName: msg.fileName || msg.FileName || null,
          fileSize: msg.fileSize || msg.FileSize || null,
          mimeType: msg.mimeType || msg.MimeType || null,
          type: msg.type !== undefined ? msg.type : (msg.Type !== undefined ? msg.Type : MessageType.Text),
          id: msg.id || msg.Id,
          content: msg.content || msg.Content || '',
          sentAt: msg.sentAt || msg.SentAt,
          sender: {
            id: msg.sender?.id || msg.Sender?.Id || msg.sender?.Id || msg.Sender?.id,
            name: msg.sender?.name || msg.Sender?.Name || '',
            email: msg.sender?.email || msg.Sender?.Email || '',
          },
          isEdited: msg.isEdited || msg.IsEdited || false,
          isDeleted: msg.isDeleted || msg.IsDeleted || false,
          editedAt: msg.editedAt || msg.EditedAt || null,
          replyTo: msg.replyTo || msg.ReplyTo || null,
          reactions: msg.reactions || msg.Reactions || [],
        }
        
        // Сохраняем реакции в состояние
        if (normalized.reactions && normalized.reactions.length > 0) {
          setMessageReactions(prev => ({
            ...prev,
            [normalized.id]: normalized.reactions,
          }))
        }
        
        // Логируем файлы для отладки
        if (normalized.fileUrl || normalized.fileName) {
          console.log('[MessagesPage] Нормализованное сообщение с файлом:', {
            id: normalized.id,
            type: normalized.type,
            fileUrl: normalized.fileUrl,
            fileName: normalized.fileName,
            fileSize: normalized.fileSize,
            mimeType: normalized.mimeType
          })
        }
        
        return normalized
      })
    },
    enabled: !!selectedConversationId,
    refetchInterval: 5000, // Обновляем каждые 5 секунд
  })

  // Загружаем список пользователей для создания бесед
  const { data: users = [] } = useQuery({
    queryKey: ['active-users'],
    queryFn: async () => {
      try {
        const response = await api.get('/users/active')
        return response.data || []
      } catch (error) {
        // Fallback: если endpoint недоступен, используем staff
        const staffData = await staffService.getAll(undefined, true) // Только активные
        return staffData.map((s: any) => ({
          id: s.userEmail || s.id,
          userId: s.userEmail || s.id,
          firstName: s.firstName,
          lastName: s.lastName,
          position: s.position,
        }))
      }
    },
    select: (data: any[]) => {
      if (!currentUserId) return data
      return data.filter((u: any) => (u.id || u.userId) !== currentUserId) // Исключаем текущего пользователя
    },
  })

  // Используем users (они уже содержат fallback на staff)
  const availableUsers = users

  // Подключаем SignalR для реального времени
  useEffect(() => {
    const connect = async () => {
      try {
        const connection = await signalRService.connectMessagesHub()
        
        // Подписываемся на события
        connection.on('NewMessage', (data: any) => {
          console.log('[MessagesPage] SignalR NewMessage:', data)
          const conversationId = data.ConversationId || data.conversationId
          // Если это текущая беседа, сразу добавляем сообщение в кэш
          if (conversationId === selectedConversationId) {
            queryClient.setQueryData(['messages', selectedConversationId], (oldMessages: any[] = []) => {
              const messageId = data.Id || data.id
              // Проверяем, нет ли уже такого сообщения (предотвращаем дублирование)
              if (oldMessages.some((m: any) => (m.id || m.Id) === messageId)) {
                console.log('[MessagesPage] Сообщение уже есть в списке, пропускаем:', messageId)
                return oldMessages
              }
              const normalizedMessage = {
                ...data,
                id: messageId,
                fileUrl: data.FileUrl || data.fileUrl || null,
                fileName: data.FileName || data.fileName || null,
                fileSize: data.FileSize || data.fileSize || null,
                mimeType: data.MimeType || data.mimeType || null,
                type: data.Type !== undefined ? data.Type : (data.type !== undefined ? data.type : MessageType.Text),
                content: data.Content || data.content || '',
                sentAt: data.SentAt || data.sentAt,
                sender: {
                  id: data.Sender?.Id || data.sender?.id || '',
                  name: data.Sender?.Name || data.sender?.name || '',
                  email: data.Sender?.Email || data.sender?.email || '',
                },
                isEdited: false,
                isDeleted: false,
              }
              console.log('[MessagesPage] Добавляем новое сообщение в кэш:', normalizedMessage.id)
              return [...oldMessages, normalizedMessage]
            })
            scrollToBottom()
          }
          // Инвалидируем для гарантии обновления
          queryClient.invalidateQueries({ queryKey: ['messages', conversationId] })
          queryClient.invalidateQueries({ queryKey: ['conversations'] })
        })

        connection.on('MessageEdited', (data: any) => {
          queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
        })

        connection.on('MessageDeleted', (messageId: string) => {
          queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
        })

        connection.on('ConversationCreated', (conversationId: string) => {
          queryClient.invalidateQueries({ queryKey: ['conversations'] })
        })

        connection.on('ConversationRead', (conversationId: string, userId: string) => {
          // Обновляем статус прочтения беседы
          queryClient.invalidateQueries({ queryKey: ['conversations'] })
          queryClient.invalidateQueries({ queryKey: ['conversation', conversationId] })
        })

        // Индикатор печати (оптимизировано: поддержка сокращенных имен)
        connection.on('UserTyping', (data: any) => {
          // Поддержка как полных, так и сокращенных имен полей (для оптимизации размера сообщений)
          const convId = data.ConversationId || data.conversationId || data.c
          const userId = data.UserId || data.userId || data.u
          const isTyping = data.IsTyping !== undefined ? data.IsTyping : (data.isTyping !== undefined ? data.isTyping : data.t)
          
          if (convId === selectedConversationId && userId !== currentUserId) {
            if (isTyping) {
              setTypingUsers(prev => new Set(prev).add(userId))
              
              // Автоматически убираем через 3 секунды
              const existingTimeout = typingTimeoutRef.current.get(userId)
              if (existingTimeout) {
                clearTimeout(existingTimeout)
              }
              
              const timeout = setTimeout(() => {
                setTypingUsers(prev => {
                  const newSet = new Set(prev)
                  newSet.delete(userId)
                  return newSet
                })
                typingTimeoutRef.current.delete(userId)
              }, 3000)
              
              typingTimeoutRef.current.set(userId, timeout)
            } else {
              setTypingUsers(prev => {
                const newSet = new Set(prev)
                newSet.delete(userId)
                return newSet
              })
              const timeout = typingTimeoutRef.current.get(userId)
              if (timeout) {
                clearTimeout(timeout)
                typingTimeoutRef.current.delete(userId)
              }
            }
          }
        })

        // Статус прочтения сообщения
        connection.on('MessageRead', (data: any) => {
          const convId = data.ConversationId || data.conversationId
          if (convId === selectedConversationId) {
            queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
          }
        })

        // Реакции
        connection.on('ReactionAdded', (data: any) => {
          const messageId = data.MessageId || data.messageId
          const emoji = data.Emoji || data.emoji
          const userId = data.UserId || data.userId
          
          setMessageReactions(prev => {
            const current = prev[messageId] || []
            const existing = current.find(r => r.emoji === emoji)
            if (existing) {
              if (!existing.userIds.includes(userId)) {
                existing.userIds.push(userId)
                existing.count++
              }
            } else {
              current.push({ emoji, count: 1, userIds: [userId] })
            }
            return { ...prev, [messageId]: current }
          })
          queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
        })

        connection.on('ReactionRemoved', (data: any) => {
          const messageId = data.MessageId || data.messageId
          const emoji = data.Emoji || data.emoji
          const userId = data.UserId || data.userId
          
          setMessageReactions(prev => {
            const current = prev[messageId] || []
            const reaction = current.find(r => r.emoji === emoji)
            if (reaction) {
              reaction.userIds = reaction.userIds.filter(id => id !== userId)
              reaction.count--
              if (reaction.count === 0) {
                return { ...prev, [messageId]: current.filter(r => r.emoji !== emoji) }
              }
            }
            return { ...prev, [messageId]: current }
          })
          queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
        })

        // Присоединяемся к группам бесед при загрузке
        if (selectedConversationId) {
          connection.invoke('JoinConversation', selectedConversationId)
        }
      } catch (error) {
        console.error('Failed to connect Messages Hub:', error)
      }
    }

    connect()

    return () => {
      // Не отключаем полностью, только покидаем группу
      if (selectedConversationId && signalRService.messagesConnection?.state === 'Connected') {
        signalRService.messagesConnection?.invoke('LeaveConversation', selectedConversationId).catch(console.error)
      }
    }
  }, [selectedConversationId, queryClient])

  // Присоединяемся к группе беседы при изменении
  useEffect(() => {
    if (selectedConversationId && signalRService.messagesConnection?.state === 'Connected') {
      signalRService.messagesConnection.invoke('JoinConversation', selectedConversationId).catch(console.error)
      // Помечаем беседу как прочитанную
      messengerService.markConversationAsRead(selectedConversationId).catch(console.error)
    }
  }, [selectedConversationId])

  // Прокрутка вниз при новых сообщениях (мемоизировано)
  const scrollToBottom = useCallback(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' })
  }, [])

  useEffect(() => {
    scrollToBottom()
  }, [messages])

  // Мутации
  const sendMessageMutation = useMutation({
    mutationFn: ({ dto, file }: { dto: SendMessageDto; file?: File }) => {
      console.log('Mutation вызывается:', { conversationId: selectedConversationId, hasFile: !!file, fileName: file?.name })
      return messengerService.sendMessage(selectedConversationId!, dto, file)
    },
    onSuccess: (data) => {
      console.log('Сообщение отправлено успешно:', data)
      // Не добавляем сообщение здесь - оно уже добавлено через SignalR
      // Просто инвалидируем для гарантии обновления
      queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
      queryClient.invalidateQueries({ queryKey: ['conversations'] })
    },
    onError: (error: any) => {
      console.error('Ошибка в mutation:', error)
      alert(`Ошибка отправки: ${error.message || 'Неизвестная ошибка'}`)
    },
  })

  // Подписываемся на SignalR уведомления о новых сообщениях
  useEffect(() => {
    const connection = signalRService.getMessagesConnection()
    if (!connection) return

    const handleNewMessage = (data: any) => {
      console.log('[MessagesPage] Получено новое сообщение через SignalR:', data)
      // Если это текущая беседа, добавляем сообщение сразу
      if (data.ConversationId === selectedConversationId || data.conversationId === selectedConversationId) {
        // Обновляем список сообщений
        queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
      }
      // Обновляем список бесед
      queryClient.invalidateQueries({ queryKey: ['conversations'] })
    }

    const handleNewMessageNotification = (data: any) => {
      // Показываем всплывающее уведомление
      const conversationId = data.ConversationId || data.conversationId
      setSnackbar({
        open: true,
        message: `${data.SenderName || data.senderName}: ${data.Preview || data.preview || 'Новое сообщение'}`,
        conversationId: conversationId,
      })

      // Обновляем список бесед и сообщений
      queryClient.invalidateQueries({ queryKey: ['conversations'] })
      if (selectedConversationId === conversationId) {
        queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
      }
    }

    connection.on('NewMessage', handleNewMessage)
    connection.on('NewMessageNotification', handleNewMessageNotification)

    return () => {
      connection.off('NewMessage', handleNewMessage)
      connection.off('NewMessageNotification', handleNewMessageNotification)
    }
  }, [selectedConversationId, queryClient])

  const createPrivateMutation = useMutation({
    mutationFn: (dto: CreatePrivateConversationDto) =>
      messengerService.createPrivateConversation(dto),
    onSuccess: (data) => {
      setSelectedConversationId(data.id)
      setCreatePrivateOpen(false)
      queryClient.invalidateQueries({ queryKey: ['conversations'] })
    },
  })

  const createGroupMutation = useMutation({
    mutationFn: (dto: CreateGroupConversationDto) =>
      messengerService.createGroupConversation(dto),
    onSuccess: (data) => {
      setSelectedConversationId(data.id)
      setCreateGroupOpen(false)
      setGroupName('')
      setGroupDescription('')
      setSelectedUsers([])
      queryClient.invalidateQueries({ queryKey: ['conversations'] })
    },
  })

  const deleteMessageMutation = useMutation({
    mutationFn: (messageId: string) => messengerService.deleteMessage(messageId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
    },
  })

  const editMessageMutation = useMutation({
    mutationFn: ({ messageId, content }: { messageId: string; content: string }) =>
      messengerService.editMessage(messageId, content),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['messages', selectedConversationId] })
      setEditingMessageId(null)
      setEditMessageText('')
    },
  })

  // Обработчики
  const handleFileSelect = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0]
    if (!file) return

    // Проверка размера (50MB)
    if (file.size > 50 * 1024 * 1024) {
      alert('Размер файла не должен превышать 50 МБ')
      return
    }

    let fileToUse = file

    // Оптимизация изображений
    if (file.type.startsWith('image/') && shouldCompressImage(file, 2)) {
      try {
        setUploadProgress(10) // Показываем прогресс сжатия
        const options = getOptimalCompressionOptions(file)
        fileToUse = await compressImage(file, options)
        setUploadProgress(0)
        console.log(`[MessagesPage] Изображение сжато: ${file.size} -> ${fileToUse.size} байт`)
      } catch (error) {
        console.error('[MessagesPage] Ошибка сжатия изображения:', error)
        // Используем оригинальный файл при ошибке
        fileToUse = file
        setUploadProgress(0)
      }
    }

    setAttachedFile(fileToUse)

    // Preview для изображений
    if (fileToUse.type.startsWith('image/')) {
      const reader = new FileReader()
      reader.onloadend = () => {
        setFilePreview(reader.result as string)
      }
      reader.readAsDataURL(fileToUse)
    } else {
      setFilePreview(null)
    }
  }

  const handleRemoveFile = useCallback(() => {
    setAttachedFile(null)
    setFilePreview(null)
    if (fileInputRef.current) {
      fileInputRef.current.value = ''
    }
  }, [])

  const handleEmojiSelect = useCallback((emoji: string) => {
    setMessageText((prev) => prev + emoji)
  }, [])

  const handleAddReaction = useCallback(async (messageId: string, emoji: string) => {
    try {
      await messengerService.addReaction(messageId, emoji)
    } catch (error) {
      console.error('Error adding reaction:', error)
    }
  }, [])

  const handleRemoveReaction = useCallback(async (messageId: string, emoji: string) => {
    try {
      await messengerService.removeReaction(messageId, emoji)
    } catch (error) {
      console.error('Error removing reaction:', error)
    }
  }, [])

  // Получаем все изображения из сообщений для галереи
  const imageMessages = useMemo(() => {
    return messages
      .filter(msg => (msg.type === MessageType.Image || msg.type === 3) && msg.fileUrl)
      .map(msg => ({ url: msg.fileUrl!, fileName: msg.fileName, id: msg.id }))
  }, [messages])

  const handleImageClick = useCallback((messageId: string) => {
    const index = imageMessages.findIndex(img => img.id === messageId)
    if (index !== -1) {
      setSelectedImageIndex(index)
    }
  }, [imageMessages])

  // Извлекаем ссылки из текста сообщения (мемоизировано)
  const extractLinks = useCallback((text: string): string[] => {
    const urlRegex = /(https?:\/\/[^\s]+)/g
    return text.match(urlRegex) || []
  }, [])

  const handleSendMessage = async () => {
    if ((!messageText.trim() && !attachedFile) || !selectedConversationId) {
      console.warn('Нельзя отправить пустое сообщение без файла')
      return
    }

    const dto: SendMessageDto = {
      content: messageText.trim(),
      type: attachedFile
        ? attachedFile.type.startsWith('image/')
          ? MessageType.Image
          : MessageType.File
        : MessageType.Text,
      replyToMessageId: replyToMessage?.id,
    }

    console.log('Отправка сообщения:', { 
      conversationId: selectedConversationId, 
      hasFile: !!attachedFile, 
      fileName: attachedFile?.name, 
      fileSize: attachedFile?.size,
      contentLength: messageText.trim().length 
    })

    try {
      await sendMessageMutation.mutateAsync({ dto, file: attachedFile || undefined })
      console.log('Сообщение успешно отправлено')
      setMessageText('')
      setReplyToMessage(null)
      setAttachedFile(null)
      setFilePreview(null)
      if (fileInputRef.current) {
        fileInputRef.current.value = ''
      }
    } catch (error: any) {
      console.error('Ошибка отправки сообщения:', error)
      alert(`Ошибка отправки сообщения: ${error.message || 'Неизвестная ошибка'}`)
    }
  }

  const handleCreatePrivate = () => {
    if (selectedUsers.length !== 1) return
    // Используем userId если есть, иначе id (для Staff)
    const userId = selectedUsers[0].userId || selectedUsers[0].id
    if (!userId) return
    
    const dto: CreatePrivateConversationDto = {
      userId: userId,
    }
    createPrivateMutation.mutate(dto)
  }

  const handleCreateGroup = () => {
    if (!groupName.trim() || selectedUsers.length === 0) return
    // Получаем userIds из выбранных пользователей
    const participantIds = selectedUsers
      .map((u) => u.userId || u.id)
      .filter((id): id is string => !!id)
    
    if (participantIds.length === 0) return
    
    const dto: CreateGroupConversationDto = {
      name: groupName.trim(),
      description: groupDescription || undefined,
      participantIds: participantIds,
    }
    createGroupMutation.mutate(dto)
  }

  const handleKeyPress = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      handleSendMessage()
    }
  }

  // Обработка печати для индикатора "печатает" (с debounce для оптимизации)
  const handleTyping = useCallback(() => {
    if (!selectedConversationId) return
    
    // Останавливаем предыдущий таймер
    const existingTimeout = typingTimeoutRef.current.get('self')
    if (existingTimeout) {
      clearTimeout(existingTimeout)
    }
    
    // Debounce: отправляем событие только если прошло 500ms с последнего ввода
    const debounceTimeout = setTimeout(() => {
      signalRService.startTyping(selectedConversationId).catch(console.error)
    }, 500)
    
    // Останавливаем печать через 2 секунды после последнего ввода
    const stopTimeout = setTimeout(() => {
      signalRService.stopTyping(selectedConversationId).catch(console.error)
      typingTimeoutRef.current.delete('self')
    }, 2000)
    
    typingTimeoutRef.current.set('self', stopTimeout)
    typingTimeoutRef.current.set('debounce', debounceTimeout)
  }, [selectedConversationId])

  // Очистка таймеров при размонтировании
  useEffect(() => {
    return () => {
      typingTimeoutRef.current.forEach(timeout => clearTimeout(timeout))
      typingTimeoutRef.current.clear()
    }
  }, [])

  // Фильтрация бесед (мемоизировано)
  const filteredConversations = useMemo(() => {
    return conversations.filter((conv) =>
      conv.name.toLowerCase().includes(searchTerm.toLowerCase())
    )
  }, [conversations, searchTerm])

  // Получаем имя собеседника для приватных бесед (мемоизировано)
  const getConversationName = useCallback((conv: Conversation) => {
    if (conv.type === ConversationType.Private) {
      const otherParticipant = conv.participants.find(
        (p) => p.userId !== currentUserId
      )
      return otherParticipant?.userName || conv.name
    }
    return conv.name
  }, [currentUserId])

  const getConversationAvatar = useCallback((conv: Conversation) => {
    if (conv.avatarUrl) return conv.avatarUrl
    if (conv.type === ConversationType.Private) {
      return null // Показывать аватар собеседника
    }
    return null
  }, [])

  if (conversationsLoading) {
    return <LoadingSpinner />
  }

  return (
    <Box sx={{ 
      height: 'calc(100vh - 64px)', 
      display: 'flex', 
      flexDirection: 'column',
      overflow: 'hidden',
      width: '100%',
    }}>
      <Grid container sx={{ flex: 1, overflow: 'hidden', height: '100%', m: 0 }}>
        {/* Список бесед - фиксированная ширина */}
        <Grid item xs={12} md={4} sx={{ 
          borderRight: 1, 
          borderColor: 'divider', 
          display: 'flex', 
          flexDirection: 'column',
          height: '100%',
          overflow: 'hidden',
          position: 'relative',
          minWidth: 0, // Важно для правильной работы flex
          maxWidth: '100%',
        }}>
          <Paper square elevation={0} sx={{ 
            p: 2, 
            borderBottom: 1, 
            borderColor: 'divider',
            flexShrink: 0,
            zIndex: 1,
            minHeight: 'fit-content',
          }}>
            <Stack direction="row" spacing={1} alignItems="center" sx={{ mb: 2 }}>
              <Typography variant="h6" sx={{ flex: 1 }}>
                Беседы
              </Typography>
              <Tooltip title="Создать группу">
                <IconButton size="small" onClick={() => setCreateGroupOpen(true)}>
                  <GroupAddIcon />
                </IconButton>
              </Tooltip>
              <Tooltip title="Новая беседа">
                <IconButton size="small" onClick={() => setCreatePrivateOpen(true)}>
                  <PersonIcon />
                </IconButton>
              </Tooltip>
            </Stack>
            <TextField
              fullWidth
              size="small"
              placeholder="Поиск бесед..."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              InputProps={{
                startAdornment: (
                  <InputAdornment position="start">
                    <SearchIcon fontSize="small" />
                  </InputAdornment>
                ),
              }}
            />
          </Paper>

          <Box sx={{ 
            flex: 1, 
            overflowY: 'auto',
            overflowX: 'hidden',
            minHeight: 0, // Важно для правильной работы flex
            width: '100%',
          }}>
            <List sx={{ width: '100%', p: 0, height: '100%' }}>
              {filteredConversations.map((conv) => (
                <ListItem
                  key={conv.id}
                  button
                  selected={conv.id === selectedConversationId}
                  onClick={() => setSelectedConversationId(conv.id)}
                  sx={{
                    '&:hover': { bgcolor: 'action.hover' },
                    '&.Mui-selected': { bgcolor: 'primary.light', color: 'primary.contrastText' },
                  }}
                  secondaryAction={
                    <IconButton
                      edge="end"
                      size="small"
                      onClick={(e) => {
                        e.stopPropagation()
                        setConversationMenuAnchor(e.currentTarget)
                        setSelectedConversationForMenu(conv)
                      }}
                    >
                      <MoreVertIcon fontSize="small" />
                    </IconButton>
                  }
                >
                  <ListItemAvatar>
                    <Badge badgeContent={conv.unreadCount > 0 ? conv.unreadCount : undefined} color="error">
                      <Avatar>
                        {conv.type === ConversationType.Group ? (
                          <GroupIcon />
                        ) : conv.isBroadcast ? (
                          <AnnouncementIcon />
                        ) : (
                          <PersonIcon />
                        )}
                      </Avatar>
                    </Badge>
                  </ListItemAvatar>
                  <ListItemText
                    primary={
                      <Box sx={{ display: 'flex', alignItems: 'center', gap: 1 }}>
                        <Typography variant="subtitle2" noWrap>
                          {getConversationName(conv)}
                        </Typography>
                        {conv.isBroadcast && (
                          <Chip label="Рассылка" size="small" color="warning" sx={{ height: 18 }} />
                        )}
                      </Box>
                    }
                    secondary={
                      <Typography variant="caption" noWrap>
                        {conv.lastMessagePreview || 'Нет сообщений'}
                      </Typography>
                    }
                  />
                  {conv.lastMessageAt && (
                    <Typography variant="caption" sx={{ ml: 1 }}>
                      {formatDistanceToNow(new Date(conv.lastMessageAt), { addSuffix: true, locale: ru })}
                    </Typography>
                  )}
                </ListItem>
              ))}
              {filteredConversations.length === 0 && (
                <Box sx={{ p: 3, textAlign: 'center' }}>
                  <Typography variant="body2" color="text.secondary">
                    Беседы не найдены
                  </Typography>
                </Box>
              )}
            </List>
          </Box>
        </Grid>

        {/* Область сообщений */}
        <Grid item xs={12} md={8} sx={{ 
          display: 'flex', 
          flexDirection: 'column',
          height: '100%',
          overflow: 'hidden',
          position: 'relative',
          minWidth: 0, // Важно для правильной работы flex
          flex: 1,
        }}>
          {selectedConversationId ? (
            <>
              {/* Заголовок беседы - фиксированный */}
              <Paper square elevation={0} sx={{ 
                p: 2, 
                borderBottom: 1, 
                borderColor: 'divider',
                flexShrink: 0,
                zIndex: 1,
              }}>
                <Stack direction="row" spacing={1} alignItems="center" justifyContent="space-between">
                  <Box>
                    <Typography variant="h6">
                      {selectedConversation ? getConversationName(selectedConversation) : 'Загрузка...'}
                    </Typography>
                    {selectedConversation && selectedConversation.type === ConversationType.Group && (
                      <Typography variant="caption" color="text.secondary">
                        {selectedConversation.participants.length} участников
                      </Typography>
                    )}
                  </Box>
                  <Menu
                    anchorEl={conversationHeaderMenuAnchor}
                    open={Boolean(conversationHeaderMenuAnchor)}
                    onClose={() => setConversationHeaderMenuAnchor(null)}
                  >
                    <MenuItem
                      onClick={async () => {
                        setConversationHeaderMenuAnchor(null)
                        try {
                          const blob = await messengerService.exportConversationJson(selectedConversationId!)
                          const url = window.URL.createObjectURL(blob)
                          const a = document.createElement('a')
                          a.href = url
                          a.download = `conversation_${selectedConversationId}_${new Date().toISOString().split('T')[0]}.json`
                          document.body.appendChild(a)
                          a.click()
                          window.URL.revokeObjectURL(url)
                          document.body.removeChild(a)
                        } catch (error: any) {
                          console.error('Ошибка экспорта JSON:', error)
                          alert(`Ошибка экспорта: ${error.message || 'Неизвестная ошибка'}`)
                        }
                      }}
                    >
                      <DownloadIcon sx={{ mr: 1 }} fontSize="small" />
                      Экспорт в JSON
                    </MenuItem>
                    <MenuItem
                      onClick={async () => {
                        setConversationHeaderMenuAnchor(null)
                        try {
                          const blob = await messengerService.exportConversationCsv(selectedConversationId!)
                          const url = window.URL.createObjectURL(blob)
                          const a = document.createElement('a')
                          a.href = url
                          a.download = `conversation_${selectedConversationId}_${new Date().toISOString().split('T')[0]}.csv`
                          document.body.appendChild(a)
                          a.click()
                          window.URL.revokeObjectURL(url)
                          document.body.removeChild(a)
                        } catch (error: any) {
                          console.error('Ошибка экспорта CSV:', error)
                          alert(`Ошибка экспорта: ${error.message || 'Неизвестная ошибка'}`)
                        }
                      }}
                    >
                      <DownloadIcon sx={{ mr: 1 }} fontSize="small" />
                      Экспорт в CSV
                    </MenuItem>
                    <MenuItem
                      onClick={async () => {
                        setConversationHeaderMenuAnchor(null)
                        try {
                          const blob = await messengerService.exportConversationFiles(selectedConversationId!)
                          const url = window.URL.createObjectURL(blob)
                          const a = document.createElement('a')
                          a.href = url
                          a.download = `conversation_${selectedConversationId}_files_${new Date().toISOString().split('T')[0]}.zip`
                          document.body.appendChild(a)
                          a.click()
                          window.URL.revokeObjectURL(url)
                          document.body.removeChild(a)
                        } catch (error: any) {
                          console.error('Ошибка экспорта файлов:', error)
                          alert(`Ошибка экспорта файлов: ${error.message || 'Неизвестная ошибка'}`)
                        }
                      }}
                    >
                      <ArchiveIcon sx={{ mr: 1 }} fontSize="small" />
                      Скачать все файлы (ZIP)
                    </MenuItem>
                  </Menu>
                  <IconButton
                    size="small"
                    onClick={(e) => setConversationHeaderMenuAnchor(e.currentTarget)}
                  >
                    <MoreVertIcon />
                  </IconButton>
                </Stack>
              </Paper>

              {/* Поиск по сообщениям */}
              {showSearch && (
                <MessageSearch
                  messages={messages}
                  onSelectMessage={(messageId) => {
                    const element = document.querySelector(`[data-message-id="${messageId}"]`)
                    element?.scrollIntoView({ behavior: 'smooth', block: 'center' })
                    element?.classList.add('highlight-message')
                    setTimeout(() => {
                      element?.classList.remove('highlight-message')
                    }, 2000)
                  }}
                  onClose={() => setShowSearch(false)}
                />
              )}

              {/* Сообщения - прокручиваемая область */}
              <Box
                ref={messagesContainerRef}
                sx={{
                  flex: 1,
                  overflowY: 'auto',
                  overflowX: 'hidden',
                  p: 2,
                  bgcolor: 'grey.50',
                  minHeight: 0, // Важно для правильной работы flex
                  '& .highlight-message': {
                    animation: 'highlight 2s ease-in-out',
                  },
                  '@keyframes highlight': {
                    '0%': { backgroundColor: 'rgba(255, 235, 59, 0.5)' },
                    '100%': { backgroundColor: 'transparent' },
                  },
                }}
              >
                {messagesLoading ? (
                  <LoadingSpinner />
                ) : messages.length === 0 ? (
                  <Box sx={{ textAlign: 'center', py: 4 }}>
                    <Typography variant="body2" color="text.secondary">
                      Нет сообщений. Начните беседу!
                    </Typography>
                  </Box>
                ) : (
                  <Stack spacing={2}>
                    {messages.map((message, index) => {
                      const showAvatar = index === 0 || messages[index - 1].sender.id !== message.sender.id
                      return (
                        <Box
                          key={message.id}
                          data-message-id={message.id}
                          sx={{
                            display: 'flex',
                            gap: 1,
                            justifyContent: message.sender.id === currentUserId ? 'flex-end' : 'flex-start',
                            flexDirection: message.sender.id === currentUserId ? 'row-reverse' : 'row',
                            transition: 'background-color 0.3s',
                          }}
                        >
                          {showAvatar && (
                            <Avatar sx={{ width: 32, height: 32 }}>
                              {message.sender.name.charAt(0).toUpperCase()}
                            </Avatar>
                          )}
                          {!showAvatar && <Box sx={{ width: 32 }} />}
                          <Paper
                            sx={{
                              p: 1.5,
                              maxWidth: '70%',
                              bgcolor: message.sender.id === currentUserId ? 'primary.main' : 'background.paper',
                              color: message.sender.id === currentUserId ? 'primary.contrastText' : 'text.primary',
                            }}
                          >
                            {showAvatar && (
                              <Typography variant="caption" sx={{ opacity: 0.8, display: 'block', mb: 0.5 }}>
                                {message.sender.name}
                              </Typography>
                            )}
                            {message.replyTo && (
                              <Box
                                sx={{
                                  borderLeft: 2,
                                  borderColor: 'divider',
                                  pl: 1,
                                  mb: 1,
                                  opacity: 0.7,
                                }}
                              >
                                <Typography variant="caption">{message.replyTo.sender.name}</Typography>
                                <Typography variant="body2" noWrap>
                                  {message.replyTo.content}
                                </Typography>
                              </Box>
                            )}
                            {message.content && (
                              <>
                                <MessageFormatter content={message.content} />
                                {/* Превью ссылок */}
                                {extractLinks(message.content).map((link, idx) => (
                                  <LinkPreview key={idx} url={link} />
                                ))}
                              </>
                            )}
                            {(() => {
                              const isImageType = message.type === MessageType.Image || message.type === 3 || message.type === 'Image'
                              const hasFileUrl = message.fileUrl && message.fileUrl !== null && message.fileUrl !== 'null' && message.fileUrl.trim() !== ''
                              
                              if (isImageType && hasFileUrl) {
                                console.log('[MessagesPage] Отображаем изображение:', {
                                  messageId: message.id,
                                  type: message.type,
                                  fileUrl: message.fileUrl,
                                  fileName: message.fileName,
                                })
                                
                                return (
                                  <Box 
                                    key={`image-${message.id}-${message.fileUrl}`}
                                    sx={{ 
                                      mt: 1, 
                                      mb: 1,
                                      cursor: 'pointer',
                                      display: 'flex',
                                      justifyContent: 'center',
                                      '&:hover': {
                                        opacity: 0.9,
                                      },
                                    }}
                                    onClick={() => handleImageClick(message.id)}
                                  >
                                    <AuthorizedImage
                                      key={`authorized-image-${message.id}-${message.fileUrl}`}
                                      src={message.fileUrl}
                                      alt={message.fileName || 'Изображение'}
                                      maxWidth="100%"
                                      maxHeight={200}
                                      style={{
                                        maxWidth: '100%',
                                        maxHeight: '200px',
                                        height: 'auto',
                                        width: 'auto',
                                      }}
                                      onError={(e) => {
                                        console.error('[MessagesPage] Ошибка загрузки изображения:', e, {
                                          messageId: message.id,
                                          fileUrl: message.fileUrl,
                                          fileName: message.fileName,
                                          type: message.type,
                                        })
                                      }}
                                    />
                                  </Box>
                                )
                              }
                              
                              return null
                            })()}
                            {(() => {
                              // Проверяем условия для отображения файла
                              const isFileType = message.type === MessageType.File || message.type === 2 || message.type === 'File'
                              const hasFileUrl = message.fileUrl && message.fileUrl !== null && message.fileUrl !== 'null'
                              
                              // Логируем для отладки
                              if ((isFileType || hasFileUrl) && !hasFileUrl) {
                                console.warn('[MessagesPage] Файл должен отображаться, но fileUrl отсутствует:', {
                                  messageId: message.id,
                                  type: message.type,
                                  fileUrl: message.fileUrl,
                                  fileName: message.fileName,
                                  fullMessage: message
                                })
                              }
                              
                              if (isFileType && hasFileUrl) {
                                return (
                                  <Box
                                    sx={{
                                      mt: 1,
                                      mb: 1,
                                      p: 1,
                                      bgcolor: 'action.hover',
                                      borderRadius: 1,
                                      display: 'flex',
                                      alignItems: 'center',
                                      gap: 1,
                                      cursor: 'pointer',
                                      '&:hover': { bgcolor: 'action.selected' },
                                    }}
                                    onClick={async () => {
                                      try {
                                        // Извлекаем имя файла из URL
                                        let fileUrl = message.fileUrl
                                        if (fileUrl && fileUrl.startsWith('/api/')) {
                                          fileUrl = fileUrl.substring(4) // Убираем '/api'
                                        }
                                        
                                        // Используем относительный путь для прокси Vite
                                        const API_URL = import.meta.env.VITE_API_URL || '/api'
                                        // Если fileUrl уже содержит /api/, используем как есть, иначе добавляем
                                        let apiUrl = fileUrl.startsWith('/api/') ? fileUrl : `${API_URL}${fileUrl.startsWith('/') ? '' : '/'}${fileUrl}`
                                        // Добавляем оригинальное имя файла в query параметр
                                        const originalFileName = message.fileName || fileUrl.split('/').pop() || 'file'
                                        const downloadUrl = `${apiUrl}?originalFileName=${encodeURIComponent(originalFileName)}`
                                        
                                        // Получаем токен для авторизации
                                        const token = localStorage.getItem('accessToken')
                                        
                                        // Загружаем файл как blob
                                        const response = await fetch(downloadUrl, {
                                          headers: token ? {
                                            'Authorization': `Bearer ${token}`
                                          } : {}
                                        })
                                        
                                        if (!response.ok) {
                                          throw new Error(`HTTP ${response.status}: ${response.statusText}`)
                                        }
                                        
                                        const blob = await response.blob()
                                        
                                        // Создаем ссылку для скачивания
                                        const url = window.URL.createObjectURL(blob)
                                        const a = document.createElement('a')
                                        a.href = url
                                        a.download = originalFileName
                                        document.body.appendChild(a)
                                        a.click()
                                        window.URL.revokeObjectURL(url)
                                        document.body.removeChild(a)
                                      } catch (error: any) {
                                        console.error('Ошибка скачивания файла:', error)
                                        alert(`Ошибка скачивания файла: ${error.message || 'Неизвестная ошибка'}`)
                                      }
                                    }}
                                  >
                                    {message.mimeType === 'application/pdf' ? (
                                      <PictureAsPdfIcon />
                                    ) : message.mimeType?.startsWith('image/') ? (
                                      <ImageIcon />
                                    ) : (
                                      <DescriptionIcon />
                                    )}
                                    <Box sx={{ flex: 1 }}>
                                      <Typography variant="body2">{message.fileName || 'Файл'}</Typography>
                                      {message.fileSize && (
                                        <Typography variant="caption" color="text.secondary">
                                          {(message.fileSize / 1024).toFixed(1)} КБ
                                        </Typography>
                                      )}
                                    </Box>
                                    <DownloadIcon fontSize="small" />
                                  </Box>
                                )
                              }
                              return null
                            })()}
                            {/* Реакции */}
                            <MessageReactions
                              messageId={message.id}
                              currentUserId={currentUserId!}
                              reactions={messageReactions[message.id] || message.reactions || []}
                              onAddReaction={handleAddReaction}
                              onRemoveReaction={handleRemoveReaction}
                            />
                            <Stack direction="row" spacing={1} justifyContent="flex-end" alignItems="center" sx={{ mt: 0.5 }}>
                              {message.isEdited && (
                                <Typography variant="caption" sx={{ opacity: 0.7 }}>
                                  Изменено
                                </Typography>
                              )}
                              <Typography variant="caption" sx={{ opacity: 0.7 }}>
                                {format(new Date(message.sentAt), 'HH:mm', { locale: ru })}
                              </Typography>
                              {/* Статус прочтения (только для отправленных сообщений) */}
                              {message.sender.id === currentUserId && message.readBy && message.readBy.length > 0 && (
                                <Tooltip
                                  title={`Прочитано ${message.readBy.length === 1 ? '1 человеком' : `${message.readBy.length} людьми`}`}
                                >
                                  <Box sx={{ display: 'flex', alignItems: 'center', ml: 0.5 }}>
                                    {message.readBy.length === 1 ? (
                                      <CheckCircleIcon sx={{ fontSize: 14, color: 'primary.main' }} />
                                    ) : (
                                      <Box sx={{ display: 'flex', gap: -0.5 }}>
                                        <CheckCircleIcon sx={{ fontSize: 14, color: 'primary.main', position: 'relative', left: 2 }} />
                                        <CheckCircleIcon sx={{ fontSize: 14, color: 'primary.main', position: 'relative', right: 2 }} />
                                      </Box>
                                    )}
                                  </Box>
                                </Tooltip>
                              )}
                              {message.sender.id === currentUserId && (!message.readBy || message.readBy.length === 0) && (
                                <Tooltip title="Отправлено">
                                  <CheckCircleIcon sx={{ fontSize: 14, color: 'text.disabled', ml: 0.5 }} />
                                </Tooltip>
                              )}
                            </Stack>
                          </Paper>
                          <Stack direction="row" spacing={0.5}>
                            <Tooltip title="Ответить">
                              <IconButton
                                size="small"
                                onClick={() => setReplyToMessage(message)}
                                sx={{ opacity: 0.5 }}
                              >
                                <ReplyIcon fontSize="small" />
                              </IconButton>
                            </Tooltip>
                            {message.sender.id === currentUserId && (
                              <>
                                <Tooltip title="Редактировать">
                                  <IconButton
                                    size="small"
                                    onClick={() => {
                                      setEditingMessageId(message.id)
                                      setEditMessageText(message.content)
                                    }}
                                    sx={{ opacity: 0.5 }}
                                  >
                                    <EditIcon fontSize="small" />
                                  </IconButton>
                                </Tooltip>
                                <Tooltip title="Удалить">
                                  <IconButton
                                    size="small"
                                    onClick={() => deleteMessageMutation.mutate(message.id)}
                                    sx={{ opacity: 0.5 }}
                                  >
                                    <DeleteIcon fontSize="small" />
                                  </IconButton>
                                </Tooltip>
                              </>
                            )}
                          </Stack>
                        </Box>
                      )
                    })}
                    <div ref={messagesEndRef} />
                  </Stack>
                )}
                {/* Индикатор печати */}
                {typingUsers.size > 0 && (
                  <Box sx={{ px: 2, py: 1, display: 'flex', alignItems: 'center', gap: 1 }}>
                    <CircularProgress size={16} />
                    <Typography variant="caption" color="text.secondary">
                      {Array.from(typingUsers).length === 1 
                        ? 'Печатает...' 
                        : `${Array.from(typingUsers).length} печатают...`}
                    </Typography>
                  </Box>
                )}
                <div ref={messagesEndRef} />
              </Box>

              {/* Поле ввода - зафиксировано внизу */}
              <Box sx={{ 
                flexShrink: 0,
                borderTop: 1,
                borderColor: 'divider',
                bgcolor: 'background.paper',
              }}>
                {replyToMessage && (
                  <Paper square elevation={0} sx={{ p: 1, borderBottom: 1, borderColor: 'divider', bgcolor: 'grey.100' }}>
                    <Stack direction="row" spacing={1} alignItems="center">
                      <Typography variant="caption" sx={{ flex: 1 }}>
                        Ответ на: {replyToMessage.sender.name} - {replyToMessage.content.substring(0, 50)}...
                      </Typography>
                      <IconButton size="small" onClick={() => setReplyToMessage(null)}>
                        <DeleteIcon fontSize="small" />
                      </IconButton>
                    </Stack>
                  </Paper>
                )}
                {attachedFile && (
                  <Paper square elevation={0} sx={{ p: 1, borderBottom: 1, borderColor: 'divider', bgcolor: 'grey.50' }}>
                    <Stack direction="row" spacing={1} alignItems="center">
                      {filePreview ? (
                        <img src={filePreview} alt="Preview" style={{ width: 50, height: 50, objectFit: 'cover', borderRadius: 4 }} />
                      ) : (
                        <AttachFileIcon />
                      )}
                      <Box sx={{ flex: 1, minWidth: 0 }}>
                        <Typography variant="body2" noWrap>
                          {attachedFile.name}
                        </Typography>
                        <Typography variant="caption" color="text.secondary">
                          {(attachedFile.size / 1024).toFixed(1)} КБ
                        </Typography>
                      </Box>
                      <IconButton size="small" onClick={handleRemoveFile}>
                        <CancelIcon fontSize="small" />
                      </IconButton>
                    </Stack>
                  </Paper>
                )}
                <Paper square elevation={0} sx={{ p: 2 }}>
                <Stack direction="row" spacing={1} alignItems="flex-end">
                  <input
                    ref={fileInputRef}
                    type="file"
                    style={{ display: 'none' }}
                    onChange={handleFileSelect}
                    accept="*/*"
                  />
                  <IconButton onClick={() => fileInputRef.current?.click()} size="small">
                    <AttachFileIcon />
                  </IconButton>
                  <IconButton onClick={() => fileInputRef.current?.click()} size="small">
                    <InsertPhotoIcon />
                  </IconButton>
                  <IconButton onClick={() => setShowSearch(true)} size="small">
                    <SearchIcon />
                  </IconButton>
                  <Box sx={{ flex: 1 }}>
                    <MentionsAutocomplete
                      users={availableUsers.map(u => ({
                        id: u.userId || u.id,
                        name: `${u.firstName} ${u.lastName}`,
                        email: u.email || '',
                      }))}
                      value={messageText}
                      onChange={setMessageText}
                      onKeyPress={handleKeyPress}
                      placeholder="Введите сообщение... (используйте @ для упоминаний, **жирный**, *курсив*)"
                      multiline
                      maxRows={4}
                    />
                  </Box>
                  <EnhancedEmojiPicker onEmojiSelect={handleEmojiSelect} />
                  <IconButton
                    color="primary"
                    onClick={handleSendMessage}
                    disabled={(!messageText.trim() && !attachedFile) || sendMessageMutation.isPending}
                  >
                    {sendMessageMutation.isPending ? (
                      <CircularProgress size={20} />
                    ) : (
                      <SendIcon />
                    )}
                  </IconButton>
                </Stack>
                </Paper>
              </Box>
            </>
          ) : (
            <Box
              sx={{
                flex: 1,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                bgcolor: 'grey.50',
              }}
            >
              <Typography variant="h6" color="text.secondary">
                Выберите беседу или создайте новую
              </Typography>
            </Box>
          )}
        </Grid>
      </Grid>

      {/* Диалог создания приватной беседы */}
      <Dialog open={createPrivateOpen} onClose={() => setCreatePrivateOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Новая беседа</DialogTitle>
        <DialogContent>
            <Autocomplete
              options={availableUsers}
              getOptionLabel={(option) => `${option.firstName} ${option.lastName}${option.position ? ` - ${option.position}` : ''}`}
              value={selectedUsers[0] || null}
              onChange={(_, value) => setSelectedUsers(value ? [value] : [])}
              renderInput={(params) => <TextField {...params} label="Выберите пользователя" />}
              renderOption={(props, option) => (
                <li {...props} key={option.id}>
                  <Box sx={{ display: 'flex', flexDirection: 'column' }}>
                    <Typography variant="body2">
                      {option.firstName} {option.lastName}
                    </Typography>
                    {option.position && (
                      <Typography variant="caption" color="text.secondary">
                        {option.position}
                      </Typography>
                    )}
                  </Box>
                </li>
              )}
            />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreatePrivateOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreatePrivate}
            disabled={selectedUsers.length !== 1 || createPrivateMutation.isPending}
          >
            Создать
          </Button>
        </DialogActions>
      </Dialog>

      {/* Диалог создания группы */}
      <Dialog open={createGroupOpen} onClose={() => setCreateGroupOpen(false)} maxWidth="sm" fullWidth>
        <DialogTitle>Создать группу</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ mt: 1 }}>
            <TextField
              fullWidth
              label="Название группы"
              value={groupName}
              onChange={(e) => setGroupName(e.target.value)}
              required
            />
            <TextField
              fullWidth
              multiline
              rows={3}
              label="Описание (необязательно)"
              value={groupDescription}
              onChange={(e) => setGroupDescription(e.target.value)}
            />
            <Autocomplete
              multiple
              options={availableUsers}
              getOptionLabel={(option) => `${option.firstName || ''} ${option.lastName || ''}${option.position ? ` - ${option.position}` : ''}`}
              value={selectedUsers}
              onChange={(_, value) => setSelectedUsers(value)}
              renderInput={(params) => <TextField {...params} label="Выберите участников" />}
              renderOption={(props, option) => (
                <li {...props} key={option.id || option.userId}>
                  <Box sx={{ display: 'flex', flexDirection: 'column' }}>
                    <Typography variant="body2">
                      {option.firstName || ''} {option.lastName || ''}
                    </Typography>
                    {option.position && (
                      <Typography variant="caption" color="text.secondary">
                        {option.position}
                      </Typography>
                    )}
                  </Box>
                </li>
              )}
            />
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setCreateGroupOpen(false)}>Отмена</Button>
          <Button
            variant="contained"
            onClick={handleCreateGroup}
            disabled={!groupName.trim() || selectedUsers.length === 0 || createGroupMutation.isPending}
          >
            Создать
          </Button>
        </DialogActions>
      </Dialog>

      {/* Меню беседы */}
      <Menu
        anchorEl={conversationMenuAnchor}
        open={Boolean(conversationMenuAnchor)}
        onClose={() => setConversationMenuAnchor(null)}
      >
        <MenuItem onClick={() => setConversationMenuAnchor(null)}>
          <EditIcon sx={{ mr: 1 }} fontSize="small" />
          Редактировать
        </MenuItem>
        <MenuItem onClick={() => setConversationMenuAnchor(null)}>
          <DeleteIcon sx={{ mr: 1 }} fontSize="small" />
          Удалить
        </MenuItem>
      </Menu>

      {/* Всплывающее уведомление о новом сообщении */}
      <Snackbar
        open={snackbar.open}
        autoHideDuration={5000}
        onClose={() => setSnackbar({ ...snackbar, open: false })}
        anchorOrigin={{ vertical: 'top', horizontal: 'right' }}
      >
        <Alert
          onClose={() => setSnackbar({ ...snackbar, open: false })}
          severity="info"
          sx={{ width: '100%', cursor: snackbar.conversationId ? 'pointer' : 'default' }}
          onClick={() => {
            if (snackbar.conversationId) {
              setSelectedConversationId(snackbar.conversationId)
              setSnackbar({ ...snackbar, open: false })
            }
          }}
        >
          {snackbar.message}
        </Alert>
      </Snackbar>

      {/* Галерея изображений */}
      {selectedImageIndex !== null && imageMessages.length > 0 && (
        <ImageGallery
          images={imageMessages}
          currentIndex={selectedImageIndex}
          open={selectedImageIndex !== null}
          onClose={() => setSelectedImageIndex(null)}
          onNavigate={setSelectedImageIndex}
        />
      )}

      {/* Диалог редактирования сообщения */}
      <Dialog
        open={editingMessageId !== null}
        onClose={() => {
          setEditingMessageId(null)
          setEditMessageText('')
        }}
        maxWidth="sm"
        fullWidth
      >
        <DialogTitle>Редактировать сообщение</DialogTitle>
        <DialogContent>
          <TextField
            fullWidth
            multiline
            rows={4}
            value={editMessageText}
            onChange={(e) => setEditMessageText(e.target.value)}
            placeholder="Введите текст сообщения..."
            sx={{ mt: 2 }}
          />
        </DialogContent>
        <DialogActions>
          <Button onClick={() => {
            setEditingMessageId(null)
            setEditMessageText('')
          }}>
            Отмена
          </Button>
          <Button
            variant="contained"
            onClick={() => {
              if (editingMessageId && editMessageText.trim()) {
                editMessageMutation.mutate({
                  messageId: editingMessageId,
                  content: editMessageText.trim(),
                })
              }
            }}
            disabled={!editMessageText.trim() || editMessageMutation.isPending}
          >
            Сохранить
          </Button>
        </DialogActions>
      </Dialog>
    </Box>
  )
}

export default MessagesPage

