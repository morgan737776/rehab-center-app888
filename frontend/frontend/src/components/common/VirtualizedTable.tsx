import React, { useRef, useState, useEffect } from 'react'
import { Table, TableBody, TableCell, TableContainer, TableHead, TableRow, Paper } from '@mui/material'

// Динамический импорт @tanstack/react-virtual
// Используем ленивую загрузку для оптимизации bundle size
let useVirtualizer: any = null
let isVirtualizationAvailable = false
let importPromise: Promise<any> | null = null

// Функция для загрузки пакета
const loadVirtualizer = async (): Promise<boolean> => {
  if (importPromise) {
    try {
      await importPromise
      return isVirtualizationAvailable
    } catch {
      return false
    }
  }
  
  importPromise = import('@tanstack/react-virtual')
    .then((module) => {
      if (module?.useVirtualizer) {
        useVirtualizer = module.useVirtualizer
        isVirtualizationAvailable = true
        return true
      } else if (module?.default?.useVirtualizer) {
        useVirtualizer = module.default.useVirtualizer
        isVirtualizationAvailable = true
        return true
      }
      isVirtualizationAvailable = false
      return false
    })
    .catch(() => {
      // Пакет не установлен или недоступен
      isVirtualizationAvailable = false
      importPromise = null
      return false
    })
  
  return importPromise
}

interface VirtualizedTableProps<T> {
  data: T[]
  columns: {
    key: string
    label: string
    width?: number | string
    render: (item: T, index: number) => React.ReactNode
  }[]
  height?: number
  estimateSize?: number
  overscan?: number
}

/**
 * Виртуализированная таблица для больших списков
 * Рендерит только видимые строки для оптимизации производительности
 */
export function VirtualizedTable<T extends { id: string }>({
  data,
  columns,
  height = 600,
  estimateSize = 60,
  overscan = 5,
}: VirtualizedTableProps<T>) {
  const parentRef = useRef<HTMLDivElement>(null)
  const [virtualizationEnabled, setVirtualizationEnabled] = useState(isVirtualizationAvailable)

  // Попытка загрузить виртуализацию при монтировании компонента
  useEffect(() => {
    if (!virtualizationEnabled) {
      loadVirtualizer()
        .then((available) => {
          setVirtualizationEnabled(available)
        })
        .catch(() => {
          // Пакет не установлен - остаемся на fallback
          setVirtualizationEnabled(false)
        })
    }
  }, [virtualizationEnabled])

  // Fallback: если пакет не установлен, используем обычную таблицу
  if (!virtualizationEnabled || !useVirtualizer) {
    return (
      <TableContainer component={Paper} sx={{ height, overflow: 'auto' }}>
        <Table stickyHeader>
          <TableHead>
            <TableRow>
              {columns.map((column) => (
                <TableCell
                  key={column.key}
                  sx={{
                    width: column.width,
                    minWidth: column.width,
                    backgroundColor: 'background.paper',
                  }}
                >
                  {column.label}
                </TableCell>
              ))}
            </TableRow>
          </TableHead>
          <TableBody>
            {data.map((item, index) => (
              <TableRow key={item.id}>
                {columns.map((column) => (
                  <TableCell key={column.key} sx={{ width: column.width }}>
                    {column.render(item, index)}
                  </TableCell>
                ))}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    )
  }

  const virtualizer = useVirtualizer({
    count: data.length,
    getScrollElement: () => parentRef.current,
    estimateSize: () => estimateSize,
    overscan,
  })

  return (
    <TableContainer
      component={Paper}
      ref={parentRef}
      sx={{
        height,
        overflow: 'auto',
      }}
    >
      <Table stickyHeader>
        <TableHead>
          <TableRow>
            {columns.map((column) => (
              <TableCell
                key={column.key}
                sx={{
                  width: column.width,
                  minWidth: column.width,
                  backgroundColor: 'background.paper',
                }}
              >
                {column.label}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody
          style={{
            height: `${virtualizer.getTotalSize()}px`,
            width: '100%',
            position: 'relative',
          }}
        >
          {virtualizer.getVirtualItems().map((virtualRow) => {
            const item = data[virtualRow.index]
            return (
              <TableRow
                key={item.id}
                style={{
                  position: 'absolute',
                  top: 0,
                  left: 0,
                  width: '100%',
                  height: `${virtualRow.size}px`,
                  transform: `translateY(${virtualRow.start}px)`,
                }}
              >
                {columns.map((column) => (
                  <TableCell key={column.key} sx={{ width: column.width }}>
                    {column.render(item, virtualRow.index)}
                  </TableCell>
                ))}
              </TableRow>
            )
          })}
        </TableBody>
      </Table>
    </TableContainer>
  )
}

