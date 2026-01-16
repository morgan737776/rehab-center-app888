/**
 * Система горячих клавиш для улучшения UX
 * Стандартные комбинации: Ctrl+S (сохранить), Ctrl+P (печать), Esc (закрыть)
 */

import { useEffect, useCallback } from 'react'

export interface KeyboardShortcut {
  key: string // Клавиша (например, 's', 'p', 'Escape')
  ctrl?: boolean // Требуется Ctrl
  shift?: boolean // Требуется Shift
  alt?: boolean // Требуется Alt
  meta?: boolean // Требуется Meta (Cmd на Mac)
  handler: (event: KeyboardEvent) => void
  description?: string // Описание для справки
  preventDefault?: boolean // Предотвратить стандартное поведение
}

/**
 * React Hook для регистрации горячих клавиш
 * 
 * @example
 * useKeyboardShortcuts([
 *   {
 *     key: 's',
 *     ctrl: true,
 *     handler: () => handleSave(),
 *     description: 'Сохранить',
 *     preventDefault: true,
 *   },
 *   {
 *     key: 'Escape',
 *     handler: () => onClose(),
 *     description: 'Закрыть',
 *   },
 * ])
 */
export function useKeyboardShortcuts(shortcuts: KeyboardShortcut[]) {
  const handleKeyDown = useCallback(
    (event: KeyboardEvent) => {
      for (const shortcut of shortcuts) {
        const keyMatches = event.key === shortcut.key || 
                           event.key.toLowerCase() === shortcut.key.toLowerCase()
        
        const ctrlMatches = shortcut.ctrl ? event.ctrlKey : !event.ctrlKey
        const shiftMatches = shortcut.shift ? event.shiftKey : !event.shiftKey
        const altMatches = shortcut.alt ? event.altKey : !event.altKey
        const metaMatches = shortcut.meta ? event.metaKey : !event.metaKey

        if (
          keyMatches &&
          ctrlMatches &&
          shiftMatches &&
          altMatches &&
          metaMatches
        ) {
          if (shortcut.preventDefault !== false) {
            event.preventDefault()
          }
          shortcut.handler(event)
          break
        }
      }
    },
    [shortcuts]
  )

  useEffect(() => {
    window.addEventListener('keydown', handleKeyDown)
    return () => {
      window.removeEventListener('keydown', handleKeyDown)
    }
  }, [handleKeyDown])
}

/**
 * Предустановленные обработчики для стандартных действий
 */
export const standardShortcuts = {
  /**
   * Сохранение (Ctrl+S или Cmd+S)
   */
  save: (handler: () => void): KeyboardShortcut => ({
    key: 's',
    ctrl: true,
    handler: () => handler(),
    description: 'Сохранить',
    preventDefault: true,
  }),

  /**
   * Печать (Ctrl+P или Cmd+P)
   */
  print: (handler: () => void): KeyboardShortcut => ({
    key: 'p',
    ctrl: true,
    handler: () => handler(),
    description: 'Печать',
    preventDefault: true,
  }),

  /**
   * Закрыть/Отмена (Esc)
   */
  close: (handler: () => void): KeyboardShortcut => ({
    key: 'Escape',
    handler: () => handler(),
    description: 'Закрыть',
    preventDefault: true,
  }),

  /**
   * Поиск (Ctrl+F или Cmd+F)
   */
  search: (handler: () => void): KeyboardShortcut => ({
    key: 'f',
    ctrl: true,
    handler: () => handler(),
    description: 'Поиск',
    preventDefault: true,
  }),

  /**
   * Новая запись (Ctrl+N или Cmd+N)
   */
  new: (handler: () => void): KeyboardShortcut => ({
    key: 'n',
    ctrl: true,
    handler: () => handler(),
    description: 'Создать новую запись',
    preventDefault: true,
  }),
}

/**
 * Компонент-обертка для модальных окон с поддержкой Esc
 */
export function useModalKeyboardShortcuts(
  onClose: () => void,
  onSave?: () => void
) {
  const shortcuts: KeyboardShortcut[] = [
    standardShortcuts.close(onClose),
  ]

  if (onSave) {
    shortcuts.push(standardShortcuts.save(onSave))
  }

  useKeyboardShortcuts(shortcuts)
}

/**
 * Компонент-обертка для форм с поддержкой Ctrl+S
 */
export function useFormKeyboardShortcuts(
  onSave: () => void,
  onCancel?: () => void
) {
  const shortcuts: KeyboardShortcut[] = [
    standardShortcuts.save(onSave),
  ]

  if (onCancel) {
    shortcuts.push(standardShortcuts.close(onCancel))
  }

  useKeyboardShortcuts(shortcuts)
}







