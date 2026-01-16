/**
 * ПРИМЕРЫ ИСПОЛЬЗОВАНИЯ useOptimisticMutation
 * 
 * Этот файл содержит примеры того, как использовать хук useOptimisticMutation
 * для оптимистичных обновлений в различных сценариях.
 */

import { useOptimisticMutation, createOptimisticListUpdate } from './useOptimisticMutation'
import { useQueryClient } from '@tanstack/react-query'
import { appointmentsService, AppointmentDto } from '@/services/appointments.service'

// ============================================
// ПРИМЕР 1: Обновление назначения с оптимистичным обновлением
// ============================================
export function useUpdateAppointmentExample() {
  const queryClient = useQueryClient()

  return useOptimisticMutation({
    mutationFn: ({ id, data }: { id: string; data: Partial<AppointmentDto> }) =>
      appointmentsService.update(id, data),
    
    // Оптимистичное обновление - сразу обновляем кэш
    onOptimisticUpdate: ({ id, data }) => {
      // Отменяем исходящие запросы
      queryClient.cancelQueries({ queryKey: ['appointments'] })
      
      // Сохраняем предыдущее состояние для отката
      const previousAppointments = queryClient.getQueryData<AppointmentDto[]>(['appointments'])
      
      // Оптимистично обновляем
      queryClient.setQueryData<AppointmentDto[]>(['appointments'], (old = []) => {
        return old.map(appointment => 
          appointment.id === id 
            ? { ...appointment, ...data }
            : appointment
        )
      })
      
      // Возвращаем функцию отката
      return () => {
        queryClient.setQueryData(['appointments'], previousAppointments)
      }
    },
    
    invalidateQueries: ['appointments'],
    successMessage: 'Назначение успешно обновлено',
    errorMessage: (error) => `Ошибка обновления: ${error.message || 'Неизвестная ошибка'}`,
  })
}

// ============================================
// ПРИМЕР 2: Создание назначения с добавлением в список
// ============================================
export function useCreateAppointmentExample() {
  const queryClient = useQueryClient()
  const listUpdater = createOptimisticListUpdate<AppointmentDto>(
    ['appointments'],
    queryClient
  )

  return useOptimisticMutation({
    mutationFn: (data: any) => appointmentsService.create(data),
    
    onOptimisticUpdate: (variables) => {
      // Создаем временное назначение с ID
      const tempAppointment: AppointmentDto = {
        id: `temp-${Date.now()}`,
        ...variables,
        status: 'Scheduled',
        createdAt: new Date().toISOString(),
      } as AppointmentDto
      
      // Добавляем в список оптимистично
      return listUpdater.addItem(tempAppointment, (item) => item.id)
    },
    
    invalidateQueries: ['appointments'],
    successMessage: 'Назначение успешно создано',
  })
}

// ============================================
// ПРИМЕР 3: Удаление назначения
// ============================================
export function useDeleteAppointmentExample() {
  const queryClient = useQueryClient()
  const listUpdater = createOptimisticListUpdate<AppointmentDto>(
    ['appointments'],
    queryClient
  )

  return useOptimisticMutation({
    mutationFn: (id: string) => appointmentsService.delete(id),
    
    onOptimisticUpdate: (id) => {
      // Удаляем из списка оптимистично
      return listUpdater.removeItem(id, (item) => item.id)
    },
    
    invalidateQueries: ['appointments'],
    successMessage: 'Назначение удалено',
    showToast: true,
  })
}

// ============================================
// ПРИМЕР 4: Массовое обновление статуса
// ============================================
export function useBulkUpdateStatusExample() {
  const queryClient = useQueryClient()

  return useOptimisticMutation({
    mutationFn: ({ ids, status }: { ids: string[]; status: string }) => {
      // Выполняем обновления параллельно
      return Promise.all(
        ids.map(id => appointmentsService.update(id, { status } as any))
      )
    },
    
    onOptimisticUpdate: ({ ids, status }) => {
      queryClient.cancelQueries({ queryKey: ['appointments'] })
      const previous = queryClient.getQueryData<AppointmentDto[]>(['appointments'])
      
      queryClient.setQueryData<AppointmentDto[]>(['appointments'], (old = []) => {
        return old.map(appointment => 
          ids.includes(appointment.id)
            ? { ...appointment, status }
            : appointment
        )
      })
      
      return () => {
        queryClient.setQueryData(['appointments'], previous)
      }
    },
    
    invalidateQueries: ['appointments'],
    successMessage: `Статус обновлен для ${ids.length} назначений`,
  })
}

// ============================================
// ПРИМЕР 5: Перемещение назначения (drag & drop)
// ============================================
export function useMoveAppointmentExample() {
  const queryClient = useQueryClient()

  return useOptimisticMutation({
    mutationFn: ({ id, newDate, newStaffId }: { 
      id: string
      newDate: Date
      newStaffId?: string 
    }) => {
      return appointmentsService.update(id, {
        scheduledDateTime: newDate.toISOString(),
        staffId: newStaffId,
      })
    },
    
    onOptimisticUpdate: ({ id, newDate, newStaffId }) => {
      queryClient.cancelQueries({ queryKey: ['appointments'] })
      const previous = queryClient.getQueryData<AppointmentDto[]>(['appointments'])
      
      queryClient.setQueryData<AppointmentDto[]>(['appointments'], (old = []) => {
        return old.map(appointment => 
          appointment.id === id
            ? { 
                ...appointment, 
                scheduledDateTime: newDate.toISOString(),
                staffId: newStaffId || appointment.staffId,
              }
            : appointment
        )
      })
      
      return () => {
        queryClient.setQueryData(['appointments'], previous)
      }
    },
    
    invalidateQueries: ['appointments'],
    // Не показываем toast для drag & drop - это слишком часто
    showToast: false,
  })
}

