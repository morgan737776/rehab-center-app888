import { useEffect, useRef, useState } from 'react'
import { signalRService } from '@/services/signalr.service'
import { useQueryClient } from '@tanstack/react-query'
import { useAuthStore } from '@/stores/authStore'

export const useSignalR = () => {
  const queryClient = useQueryClient()
  const { isAuthenticated } = useAuthStore()
  const [isConnected, setIsConnected] = useState(false)
  const connectedRef = useRef(false)
  const handlersRef = useRef<Array<() => void>>([])

  useEffect(() => {
    if (!isAuthenticated) {
      if (connectedRef.current) {
        signalRService.disconnectAll()
        connectedRef.current = false
      }
      setIsConnected(false)
      return
    }

    // Если уже подключено, не подключаемся снова
    if (connectedRef.current) {
      return
    }

    let mounted = true

    const connect = async () => {
      try {
        // Проверяем, не подключены ли уже hubs
        // Подключаем все hubs только если они еще не подключены
        // Подключаем hubs с обработкой ошибок - не критично, если не подключится
        await Promise.allSettled([
          signalRService.connectScheduleHub().catch(err => {
            console.warn('Failed to connect Schedule Hub:', err)
            return null
          }),
          signalRService.connectNotificationHub().catch(err => {
            console.warn('Failed to connect Notification Hub:', err)
            return null
          }),
          signalRService.connectStaffStatusHub().catch(err => {
            console.warn('Failed to connect Staff Status Hub:', err)
            return null
          }),
          signalRService.connectMessagesHub().catch(err => {
            console.warn('Failed to connect Messages Hub:', err)
            return null
          }),
        ])

        if (!mounted) return
        connectedRef.current = true
        setIsConnected(true)

        // Создаем обработчики событий расписания
        const scheduleUpdatedHandler = (data: any) => {
          console.log('Schedule updated:', data)
          queryClient.invalidateQueries({ queryKey: ['appointments'] })
          queryClient.invalidateQueries({ queryKey: ['schedule'] })
        }

        const appointmentCreatedHandler = (data: any) => {
          console.log('Appointment created:', data)
          // Для создания назначения все еще нужна инвалидация, так как это новый объект
          // Но можно оптимизировать, если сервер отправляет полный объект
          queryClient.invalidateQueries({ queryKey: ['appointments'] })
        }

        const appointmentUpdatedHandler = (data: any) => {
          console.log('Appointment updated (Delta Sync):', data)
          
          // Delta Sync: обновляем только измененные поля вместо полной инвалидации
          if (data.changes && Object.keys(data.changes).length > 0) {
            // Частичное обновление кэша списка назначений
            queryClient.setQueryData(['appointments'], (old: any[] = []) => {
              if (!old || !Array.isArray(old)) return old
              
              return old.map((apt: any) => {
                const aptId = apt.id || apt.Id
                const updateId = data.appointmentId || data.id
                if (aptId === updateId) {
                  // Применяем только изменения
                  return { ...apt, ...data.changes }
                }
                return apt
              })
            })
            
            // Обновляем отдельный запрос назначения, если он есть
            const appointmentId = data.appointmentId || data.id
            if (appointmentId) {
              queryClient.setQueryData(['appointment', appointmentId], (old: any) => {
                if (!old) return old
                return { ...old, ...data.changes }
              })
              
              // Также обновляем в запросах с диапазоном дат
              queryClient.setQueriesData(
                { queryKey: ['appointments'], exact: false },
                (old: any) => {
                  if (!old || !Array.isArray(old)) return old
                  return old.map((apt: any) => {
                    const aptId = apt.id || apt.Id
                    if (aptId === appointmentId) {
                      return { ...apt, ...data.changes }
                    }
                    return apt
                  })
                }
              )
            }
          } else {
            // Fallback: если изменений нет, инвалидируем (обратная совместимость)
            queryClient.invalidateQueries({ queryKey: ['appointments'] })
            const appointmentId = data.appointmentId || data.id
            if (appointmentId) {
              queryClient.invalidateQueries({ queryKey: ['appointment', appointmentId] })
            }
          }
        }

        const appointmentCancelledHandler = (data: any) => {
          console.log('Appointment cancelled:', data)
          queryClient.invalidateQueries({ queryKey: ['appointments'] })
        }

        const conflictDetectedHandler = (data: any) => {
          console.warn('Conflict detected:', data)
          // Можно показать toast уведомление
        }

        const committeeAppointmentScheduledHandler = (data: any) => {
          console.log('Committee appointment scheduled:', data)
          queryClient.invalidateQueries({ queryKey: ['committee-schedule'] })
          queryClient.invalidateQueries({ queryKey: ['committee-slots'] })
        }

        const notificationReceivedHandler = async (notification: any) => {
          console.log('Notification received:', notification)
          queryClient.invalidateQueries({ queryKey: ['notifications'] })
          
          // Если уведомление связано с койками, обновляем данные кроватей
          if (notification.bedId || 
              notification.title?.includes('койк') || 
              notification.title?.includes('заселен') || 
              notification.title?.includes('выписан') ||
              notification.title?.includes('Изменение статуса койки') ||
              notification.message?.includes('койк')) {
            // Инвалидируем кеш
            await Promise.all([
              queryClient.invalidateQueries({ queryKey: ['beds-wards'] }),
              queryClient.invalidateQueries({ queryKey: ['dashboard-stats'] })
            ])
            
            // Явно перезапрашиваем данные
            queryClient.refetchQueries({ queryKey: ['beds-wards'] })
          }
          
          // Можно показать toast уведомление
        }

        const staffStatusChangedHandler = (data: any) => {
          console.log('Staff status changed:', data)
          queryClient.invalidateQueries({ queryKey: ['staff'] })
        }

        // Регистрируем обработчики
        signalRService.onScheduleUpdated(scheduleUpdatedHandler)
        signalRService.onAppointmentCreated(appointmentCreatedHandler)
        signalRService.onAppointmentUpdated(appointmentUpdatedHandler)
        signalRService.onAppointmentCancelled(appointmentCancelledHandler)
        signalRService.onConflictDetected(conflictDetectedHandler)
        signalRService.onNotificationReceived(notificationReceivedHandler)
        signalRService.onStaffStatusChanged(staffStatusChangedHandler)
        signalRService.onCommitteeAppointmentScheduled(committeeAppointmentScheduledHandler)

        // Сохраняем ссылки для очистки (если будет метод для отписки)
        handlersRef.current = [
          () => {
            // В будущем можно добавить методы off для отписки
          },
        ]
      } catch (error) {
        console.error('Failed to connect SignalR:', error)
        if (mounted) {
          connectedRef.current = false
          setIsConnected(false)
        }
      }
    }

    connect()

    return () => {
      mounted = false
      // Не отключаем при размонтировании, если пользователь еще авторизован
      // Отключим только при выходе из системы или при изменении isAuthenticated
      if (!isAuthenticated) {
        connectedRef.current = false
        signalRService.disconnectAll()
        setIsConnected(false)
      }
    }
  }, [isAuthenticated]) // Убираем queryClient из зависимостей, чтобы избежать переподключений

  return {
    isConnected,
    scheduleConnection: signalRService.scheduleConnection,
    notificationConnection: signalRService.notificationConnection,
    staffStatusConnection: signalRService.staffStatusConnection,
    messagesConnection: signalRService.messagesConnection,
  }
}

// Hook для подписки на обновления расписания конкретной даты
export const useScheduleUpdates = (date?: Date) => {
  const { isConnected } = useSignalR()

  useEffect(() => {
    if (isConnected && date) {
      signalRService.subscribeToSchedule(date)
    }
  }, [isConnected, date])
}

// Hook для подписки на конфликты расписания
export const useScheduleConflicts = () => {
  const { isConnected } = useSignalR()
  const [conflicts, setConflicts] = useState<any[]>([])

  useEffect(() => {
    if (isConnected) {
      signalRService.subscribeToConflicts()
      signalRService.onConflictDetected((data) => {
        setConflicts((prev) => [...prev, data])
      })
    }

    return () => {
      setConflicts([])
    }
  }, [isConnected])

  return conflicts
}

// Hook для подписки на уведомления
export const useNotifications = () => {
  const { isConnected } = useSignalR()
  const [notifications, setNotifications] = useState<any[]>([])

  useEffect(() => {
    if (isConnected) {
      signalRService.onNotificationReceived((notification) => {
        setNotifications((prev) => [notification, ...prev].slice(0, 50)) // Последние 50
      })
    }
  }, [isConnected])

  return notifications
}

