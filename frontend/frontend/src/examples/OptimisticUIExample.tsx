/**
 * Пример использования Optimistic UI для мгновенного обновления интерфейса
 * 
 * Этот компонент демонстрирует, как использовать оптимистичные обновления
 * для улучшения воспринимаемой производительности приложения
 */

import React from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  Button,
  List,
  ListItem,
  ListItemText,
  IconButton,
  CircularProgress,
  Alert,
  Box,
} from '@mui/material'
import { Delete, Edit } from '@mui/icons-material'
import {
  createOptimisticAddToList,
  createOptimisticRemoveFromList,
  createOptimisticUpdateInList,
  rollbackOptimisticUpdate,
} from '../utils/optimisticUpdates'
import { useFormKeyboardShortcuts } from '../utils/keyboardShortcuts'

// Пример сервиса (замените на реальный)
const exampleService = {
  getItems: async () => {
    // Симуляция задержки сети
    await new Promise(resolve => setTimeout(resolve, 1000))
    return [
      { id: '1', name: 'Элемент 1', description: 'Описание 1' },
      { id: '2', name: 'Элемент 2', description: 'Описание 2' },
    ]
  },
  createItem: async (data: { name: string; description: string }) => {
    await new Promise(resolve => setTimeout(resolve, 1500))
    return { id: Date.now().toString(), ...data }
  },
  updateItem: async (id: string, data: { name: string; description: string }) => {
    await new Promise(resolve => setTimeout(resolve, 1500))
    return { id, ...data }
  },
  deleteItem: async (id: string) => {
    await new Promise(resolve => setTimeout(resolve, 1000))
  },
}

interface Item {
  id: string
  name: string
  description: string
}

export const OptimisticUIExample: React.FC = () => {
  const queryClient = useQueryClient()
  const queryKey = ['example-items']

  // Загрузка списка
  const { data: items = [], isLoading } = useQuery({
    queryKey,
    queryFn: exampleService.getItems,
  })

  // Создание с оптимистичным обновлением
  const createMutation = useMutation({
    mutationFn: (data: { name: string; description: string }) =>
      exampleService.createItem(data),
    onMutate: createOptimisticAddToList<Item, { name: string; description: string }>(
      queryKey,
      (variables) => ({
        id: `temp-${Date.now()}`, // Временный ID
        name: variables.name,
        description: variables.description,
      })
    ),
    onError: (err, variables, context) => {
      rollbackOptimisticUpdate(context, queryKey, queryClient)
      alert('Ошибка создания элемента')
    },
    onSuccess: (newItem, variables, context) => {
      // Заменяем временный элемент на реальный
      const currentItems = queryClient.getQueryData<Item[]>(queryKey) || []
      queryClient.setQueryData<Item[]>(
        queryKey,
        currentItems.map(item =>
          item.id.startsWith('temp-') ? newItem : item
        )
      )
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey })
    },
  })

  // Удаление с оптимистичным обновлением
  const deleteMutation = useMutation({
    mutationFn: (id: string) => exampleService.deleteItem(id),
    onMutate: createOptimisticRemoveFromList<Item>(
      queryKey,
      (item) => item.id
    ),
    onError: (err, id, context) => {
      rollbackOptimisticUpdate(context, queryKey, queryClient)
      alert('Ошибка удаления элемента')
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey })
    },
  })

  // Обновление с оптимистичным обновлением
  const updateMutation = useMutation({
    mutationFn: ({ id, data }: { id: string; data: { name: string; description: string } }) =>
      exampleService.updateItem(id, data),
    onMutate: createOptimisticUpdateInList<Item, { id: string; name: string; description: string }>(
      queryKey,
      (item) => item.id,
      (item, variables) => ({ ...item, ...variables })
    ),
    onError: (err, variables, context) => {
      rollbackOptimisticUpdate(context, queryKey, queryClient)
      alert('Ошибка обновления элемента')
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey })
    },
  })

  // Горячие клавиши для сохранения
  useFormKeyboardShortcuts(
    () => {
      // Ctrl+S для сохранения (пример)
      console.log('Сохранение через Ctrl+S')
    },
    () => {
      // Esc для отмены
      console.log('Отмена через Esc')
    }
  )

  const handleCreate = () => {
    createMutation.mutate({
      name: `Новый элемент ${Date.now()}`,
      description: 'Описание нового элемента',
    })
  }

  const handleDelete = (id: string) => {
    deleteMutation.mutate(id)
  }

  const handleUpdate = (id: string) => {
    updateMutation.mutate({
      id,
      data: {
        name: `Обновленный элемент ${Date.now()}`,
        description: 'Обновленное описание',
      },
    })
  }

  if (isLoading) {
    return <CircularProgress />
  }

  return (
    <Box sx={{ p: 3 }}>
      <Alert severity="info" sx={{ mb: 2 }}>
        Это пример Optimistic UI. Элементы обновляются мгновенно, до получения ответа от сервера.
        Попробуйте создать, обновить или удалить элемент - интерфейс отреагирует сразу!
      </Alert>

      <Button
        variant="contained"
        onClick={handleCreate}
        disabled={createMutation.isPending}
        sx={{ mb: 2 }}
      >
        {createMutation.isPending ? 'Создание...' : 'Создать элемент (Optimistic)'}
      </Button>

      <List>
        {items.map((item) => (
          <ListItem
            key={item.id}
            secondaryAction={
              <Box>
                <IconButton
                  edge="end"
                  onClick={() => handleUpdate(item.id)}
                  disabled={updateMutation.isPending}
                >
                  <Edit />
                </IconButton>
                <IconButton
                  edge="end"
                  onClick={() => handleDelete(item.id)}
                  disabled={deleteMutation.isPending}
                  color="error"
                >
                  <Delete />
                </IconButton>
              </Box>
            }
          >
            <ListItemText
              primary={item.name}
              secondary={item.description}
            />
          </ListItem>
        ))}
      </List>

      {(createMutation.isPending || deleteMutation.isPending || updateMutation.isPending) && (
        <Alert severity="info" sx={{ mt: 2 }}>
          Операция выполняется в фоне...
        </Alert>
      )}
    </Box>
  )
}







