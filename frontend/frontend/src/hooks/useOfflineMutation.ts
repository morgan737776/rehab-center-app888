// src/hooks/useOfflineMutation.ts
import { useMutation, useQueryClient, type UseMutationOptions } from '@tanstack/react-query'
import { offlineService } from '@/services/offline.service'

/**
 * Хук для создания мутаций с поддержкой офлайн-режима
 * Автоматически добавляет операции в очередь при офлайн-режиме
 */
export function useOfflineMutation<TData = unknown, TVariables = unknown, TContext = unknown>(
  mutationFn: (variables: TVariables) => Promise<TData>,
  options?: Omit<UseMutationOptions<TData, Error, TVariables, TContext>, 'mutationFn'> & {
    operationType: string
    priority?: 'low' | 'normal' | 'high'
    onOfflineEnqueue?: (operationId: string, variables: TVariables) => void
  }
) {
  const queryClient = useQueryClient()
  const operationType = options?.operationType || 'UNKNOWN_OPERATION'
  const priority = options?.priority || 'normal'

  return useMutation<TData, Error, TVariables, TContext>({
    ...options,
    mutationFn: async (variables: TVariables) => {
      // Проверяем, есть ли подключение к интернету
      if (!offlineService.isOnline() && offlineService.isAvailable()) {
        // Если офлайн, добавляем операцию в очередь
        try {
          const operationId = await offlineService.enqueueOperation(
            operationType,
            { variables },
            priority
          )

          // Вызываем callback, если предоставлен
          if (options?.onOfflineEnqueue) {
            options.onOfflineEnqueue(operationId, variables)
          }

          // Возвращаем локальный результат для оптимистичного обновления
          // Если mutationFn возвращает данные, которые можно сериализовать, используем их
          // Иначе возвращаем временный ID
          return {
            id: `offline-${operationId}`,
            ...(variables as any),
            createdAt: new Date().toISOString(),
          } as TData
        } catch (error) {
          console.error(`[useOfflineMutation] Failed to enqueue operation ${operationType}:`, error)
          throw error
        }
      }

      // Если онлайн, выполняем запрос напрямую
      return mutationFn(variables)
    },
    onSuccess: (data, variables, context) => {
      // Показываем уведомление, если операция добавлена в очередь
      if (data && typeof data === 'object' && 'id' in data && String(data.id).startsWith('offline-')) {
        console.log(`[useOfflineMutation] Operation ${operationType} enqueued for sync when connection restored`)
      }

      // Вызываем оригинальный onSuccess, если предоставлен
      if (options?.onSuccess) {
        options.onSuccess(data, variables, context)
      }
    },
    onError: (error, variables, context) => {
      // Вызываем оригинальный onError, если предоставлен
      if (options?.onError) {
        options.onError(error, variables, context)
      }
    },
  })
}


