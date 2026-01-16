/**
 * Утилиты для Optimistic UI обновлений
 * Позволяют мгновенно обновлять интерфейс до получения ответа от сервера
 */

import { QueryClient } from '@tanstack/react-query'

export interface OptimisticUpdateConfig<TData, TVariables> {
  queryKey: any[]
  updateFn: (oldData: TData | undefined, variables: TVariables) => TData
  rollbackFn?: (oldData: TData | undefined) => void
}

/**
 * Создает оптимистичное обновление для мутации
 * 
 * @example
 * const mutation = useMutation({
 *   mutationFn: updatePatient,
 *   onMutate: createOptimisticUpdate({
 *     queryKey: ['patients', patientId],
 *     updateFn: (old, variables) => ({ ...old, ...variables }),
 *   }),
 *   onError: (err, variables, context) => {
 *     // Автоматический rollback через context
 *   },
 * })
 */
export function createOptimisticUpdate<TData, TVariables>(
  config: OptimisticUpdateConfig<TData, TVariables>
) {
  return async (variables: TVariables, queryClient: QueryClient) => {
    // Отменяем исходящие запросы для этого queryKey
    await queryClient.cancelQueries({ queryKey: config.queryKey })

    // Сохраняем предыдущее значение для rollback
    const previousData = queryClient.getQueryData<TData>(config.queryKey)

    // Оптимистично обновляем кэш
    if (previousData) {
      queryClient.setQueryData<TData>(
        config.queryKey,
        config.updateFn(previousData, variables)
      )
    }

    // Возвращаем контекст для rollback
    return { previousData }
  }
}

/**
 * Создает оптимистичное обновление для списков (добавление элемента)
 */
export function createOptimisticAddToList<TItem, TVariables>(
  queryKey: any[],
  itemFactory: (variables: TVariables) => TItem
) {
  return async (variables: TVariables, queryClient: QueryClient) => {
    await queryClient.cancelQueries({ queryKey })

    const previousData = queryClient.getQueryData<TItem[]>(queryKey) || []

    // Добавляем новый элемент в начало списка
    const newItem = itemFactory(variables)
    queryClient.setQueryData<TItem[]>(queryKey, [newItem, ...previousData])

    return { previousData, newItem }
  }
}

/**
 * Создает оптимистичное обновление для списков (удаление элемента)
 */
export function createOptimisticRemoveFromList<TItem>(
  queryKey: any[],
  idExtractor: (item: TItem) => string
) {
  return async (id: string, queryClient: QueryClient) => {
    await queryClient.cancelQueries({ queryKey })

    const previousData = queryClient.getQueryData<TItem[]>(queryKey) || []
    const removedItem = previousData.find(item => idExtractor(item) === id)

    // Удаляем элемент из списка
    queryClient.setQueryData<TItem[]>(
      queryKey,
      previousData.filter(item => idExtractor(item) !== id)
    )

    return { previousData, removedItem }
  }
}

/**
 * Создает оптимистичное обновление для списков (обновление элемента)
 */
export function createOptimisticUpdateInList<TItem, TVariables>(
  queryKey: any[],
  idExtractor: (item: TItem) => string,
  updateFn: (item: TItem, variables: TVariables) => TItem
) {
  return async (variables: TVariables & { id: string }, queryClient: QueryClient) => {
    await queryClient.cancelQueries({ queryKey })

    const previousData = queryClient.getQueryData<TItem[]>(queryKey) || []

    // Обновляем элемент в списке
    queryClient.setQueryData<TItem[]>(
      queryKey,
      previousData.map(item =>
        idExtractor(item) === variables.id
          ? updateFn(item, variables)
          : item
      )
    )

    return { previousData }
  }
}

/**
 * Rollback функция для использования в onError
 */
export function rollbackOptimisticUpdate<TData>(
  context: { previousData?: TData } | undefined,
  queryKey: any[],
  queryClient: QueryClient
) {
  if (context?.previousData !== undefined) {
    queryClient.setQueryData(queryKey, context.previousData)
  }
}







