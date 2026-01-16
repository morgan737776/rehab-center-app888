import { useMutation, useQueryClient, UseMutationOptions, UseMutationResult } from '@tanstack/react-query'
import { toast } from '../components/common/Toast'

/**
 * Хук для optimistic updates в React Query мутациях
 * Автоматически обновляет кэш до получения ответа от сервера,
 * а при ошибке откатывает изменения
 */
export function useOptimisticMutation<TData, TVariables, TError = Error>(
  options: UseMutationOptions<TData, TError, TVariables> & {
    /**
     * Функция для оптимистичного обновления кэша
     * Вызывается сразу при запуске мутации
     */
    onOptimisticUpdate?: (variables: TVariables) => void | (() => void)
    
    /**
     * Ключи запросов для инвалидации после успешной мутации
     */
    invalidateQueries?: string[]
    
    /**
     * Показывать ли toast-уведомления
     */
    showToast?: boolean
    
    /**
     * Сообщения для toast
     */
    successMessage?: string
    errorMessage?: string | ((error: TError) => string)
  }
): UseMutationResult<TData, TError, TVariables> {
  const queryClient = useQueryClient()

  const {
    onOptimisticUpdate,
    invalidateQueries = [],
    showToast: showToastOption = true,
    successMessage,
    errorMessage,
    onSuccess,
    onError,
    ...mutationOptions
  } = options

  const mutation = useMutation<TData, TError, TVariables>({
    ...mutationOptions,
    onMutate: async (variables) => {
      // Отменяем исходящие запросы для избежания конфликтов
      if (invalidateQueries.length > 0) {
        await queryClient.cancelQueries({ queryKey: invalidateQueries })
      }

      // Сохраняем предыдущее состояние для отката
      const previousData = invalidateQueries.map(key => ({
        key,
        data: queryClient.getQueryData(key)
      }))

      // Выполняем оптимистичное обновление
      let rollback: (() => void) | undefined
      if (onOptimisticUpdate) {
        const result = onOptimisticUpdate(variables)
        if (typeof result === 'function') {
          rollback = result
        }
      }

      return { previousData, rollback }
    },
    onError: (error, variables, context) => {
      const axiosError = error as any
      
      // Для 404 (не найдено) не откатываем изменения, так как ресурс уже удален
      // Это означает, что цель (удаление) уже достигнута
      if (axiosError?.response?.status === 404) {
        // Не откатываем изменения - услуга уже удалена на сервере
        // Просто обновляем данные с сервера
        if (invalidateQueries.length > 0) {
          invalidateQueries.forEach(key => {
            queryClient.invalidateQueries({ queryKey: [key] })
          })
        }
        
        // Показываем информационное сообщение вместо ошибки (только если errorMessage не null)
        if (showToastOption) {
          const message = typeof errorMessage === 'function' 
            ? errorMessage(error)
            : errorMessage || 'Ресурс не найден или уже удален'
          // Если errorMessage вернул null, не показываем toast
          if (message !== null && message !== undefined) {
            toast.info(message)
          }
        }
        
        // Вызываем пользовательский onError
        if (onError) {
          onError(error, variables, { ...context, skipRollback: true })
        }
        return
      }

      // Откатываем изменения при других ошибках
      if (context?.previousData) {
        context.previousData.forEach(({ key, data }) => {
          queryClient.setQueryData(key, data)
        })
      }

      // Вызываем rollback функцию если она была возвращена
      if (context?.rollback) {
        context.rollback()
      }

      // Специальная обработка конфликтов версий (409)
      if (axiosError?.response?.status === 409) {
        // Конфликт версий - обновляем данные с сервера
        if (showToastOption) {
          toast.error('Данные были изменены другим пользователем. Загружаем актуальную версию...')
        }
        
        // Инвалидируем запросы для получения актуальных данных
        if (invalidateQueries.length > 0) {
          invalidateQueries.forEach(key => {
            queryClient.invalidateQueries({ queryKey: [key] })
          })
        }
        
        // Вызываем пользовательский onError с флагом конфликта
        if (onError) {
          onError(error, variables, { ...context, isConflict: true })
        }
        return
      }

      // Показываем ошибку
      if (showToastOption) {
        const message = typeof errorMessage === 'function' 
          ? errorMessage(error)
          : errorMessage || 'Произошла ошибка при выполнении операции'
        toast.error(message)
      }

      // Вызываем пользовательский onError
      if (onError) {
        onError(error, variables, context)
      }
    },
    onSuccess: (data, variables, context) => {
      // Инвалидируем запросы для обновления данных
      if (invalidateQueries.length > 0) {
        invalidateQueries.forEach(key => {
          queryClient.invalidateQueries({ queryKey: [key] })
        })
      }

      // Показываем успех
      if (showToastOption && successMessage) {
        toast.success(successMessage)
      }

      // Вызываем пользовательский onSuccess
      if (onSuccess) {
        onSuccess(data, variables, context)
      }
    },
    onSettled: () => {
      // Всегда обновляем данные после завершения (успех или ошибка)
      if (invalidateQueries.length > 0) {
        invalidateQueries.forEach(key => {
          queryClient.invalidateQueries({ queryKey: [key] })
        })
      }
    }
  })

  return mutation
}

/**
 * Хелпер для создания optimistic update функции
 * для списков (добавление/удаление/обновление элементов)
 */
export function createOptimisticListUpdate<TItem>(
  queryKey: string[],
  queryClient: ReturnType<typeof useQueryClient>
) {
  return {
    /**
     * Оптимистично добавляет элемент в список
     */
    addItem: (newItem: TItem, getKey: (item: TItem) => string | number) => {
      return () => {
        queryClient.setQueryData<TItem[]>(queryKey, (old = []) => {
          // Проверяем, нет ли уже такого элемента
          const key = getKey(newItem)
          if (old.some(item => getKey(item) === key)) {
            return old
          }
          return [...old, newItem]
        })
      }
    },

    /**
     * Оптимистично удаляет элемент из списка
     */
    removeItem: (itemKey: string | number, getKey: (item: TItem) => string | number) => {
      return () => {
        queryClient.setQueryData<TItem[]>(queryKey, (old = []) => {
          return old.filter(item => getKey(item) !== itemKey)
        })
      }
    },

    /**
     * Оптимистично обновляет элемент в списке
     */
    updateItem: (updatedItem: TItem, getKey: (item: TItem) => string | number) => {
      return () => {
        queryClient.setQueryData<TItem[]>(queryKey, (old = []) => {
          const key = getKey(updatedItem)
          return old.map(item => getKey(item) === key ? updatedItem : item)
        })
      }
    }
  }
}

