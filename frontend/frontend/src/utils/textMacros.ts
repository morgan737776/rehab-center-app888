/**
 * Система текстовых макросов (Text Expansion)
 * Врачи могут использовать шорткаты типа /осмотр для быстрой вставки текста
 */

export interface TextMacro {
  shortcut: string // Шорткат (например, "/осмотр")
  text: string // Текст для вставки
  description?: string // Описание макроса
  category?: string // Категория (например, "Осмотр", "Диагноз", "Лечение")
}

// Предустановленные макросы
// Поддерживаются оба триггера: `/` и `.` (например, `/осмотр` или `.осмотр`)
export const defaultMacros: TextMacro[] = [
  {
    shortcut: '/осмотр',
    text: 'Состояние удовлетворительное. Кожные покровы чистые, обычной окраски. Зев спокоен. Дыхание везикулярное, хрипов нет. Тоны сердца ясные, ритмичные. Живот мягкий, безболезненный. Стул регулярный. Мочеиспускание свободное, безболезненное.',
    description: 'Стандартный осмотр пациента',
    category: 'Осмотр',
  },
  {
    shortcut: '.осмотр',
    text: 'Состояние удовлетворительное. Кожные покровы чистые, обычной окраски. Зев спокоен. Дыхание везикулярное, хрипов нет. Тоны сердца ясные, ритмичные. Живот мягкий, безболезненный. Стул регулярный. Мочеиспускание свободное, безболезненное.',
    description: 'Стандартный осмотр пациента',
    category: 'Осмотр',
  },
  {
    shortcut: '/жалобы',
    text: 'Жалоб не предъявляет.',
    description: 'Отсутствие жалоб',
    category: 'Осмотр',
  },
  {
    shortcut: '.жалобы',
    text: 'Жалоб не предъявляет.',
    description: 'Отсутствие жалоб',
    category: 'Осмотр',
  },
  {
    shortcut: '/норма',
    text: 'Жалоб нет, состояние удовлетворительное.',
    description: 'Нормальное состояние',
    category: 'Осмотр',
  },
  {
    shortcut: '.норма',
    text: 'Жалоб нет, состояние удовлетворительное.',
    description: 'Нормальное состояние',
    category: 'Осмотр',
  },
  {
    shortcut: '/анемия',
    text: 'Анемия легкой степени. Рекомендовано: препараты железа, витамины группы B, контроль ОАК через 2 недели.',
    description: 'Диагноз анемии',
    category: 'Диагноз',
  },
  {
    shortcut: '.анемия',
    text: 'Анемия легкой степени. Рекомендовано: препараты железа, витамины группы B, контроль ОАК через 2 недели.',
    description: 'Диагноз анемии',
    category: 'Диагноз',
  },
  {
    shortcut: '/гипертония',
    text: 'Артериальная гипертензия. АД стабильное на фоне терапии. Рекомендовано: контроль АД 2 раза в день, диета с ограничением соли.',
    description: 'Гипертония',
    category: 'Диагноз',
  },
  {
    shortcut: '.гипертония',
    text: 'Артериальная гипертензия. АД стабильное на фоне терапии. Рекомендовано: контроль АД 2 раза в день, диета с ограничением соли.',
    description: 'Гипертония',
    category: 'Диагноз',
  },
  {
    shortcut: '/диабет',
    text: 'Сахарный диабет 2 типа, компенсированный. Гликемия в пределах нормы на фоне терапии. Рекомендовано: контроль глюкозы, диета.',
    description: 'Сахарный диабет',
    category: 'Диагноз',
  },
  {
    shortcut: '.диабет',
    text: 'Сахарный диабет 2 типа, компенсированный. Гликемия в пределах нормы на фоне терапии. Рекомендовано: контроль глюкозы, диета.',
    description: 'Сахарный диабет',
    category: 'Диагноз',
  },
  {
    shortcut: '/реабилитация',
    text: 'Назначена программа реабилитации. Рекомендовано: ЛФК, массаж, физиотерапия. Контроль эффективности через 2 недели.',
    description: 'Программа реабилитации',
    category: 'Лечение',
  },
  {
    shortcut: '.реабилитация',
    text: 'Назначена программа реабилитации. Рекомендовано: ЛФК, массаж, физиотерапия. Контроль эффективности через 2 недели.',
    description: 'Программа реабилитации',
    category: 'Лечение',
  },
  {
    shortcut: '/выписка',
    text: 'Выписан в удовлетворительном состоянии. Рекомендации: амбулаторное наблюдение, контроль через 1 месяц.',
    description: 'Выписка пациента',
    category: 'Лечение',
  },
  {
    shortcut: '.выписка',
    text: 'Выписан в удовлетворительном состоянии. Рекомендации: амбулаторное наблюдение, контроль через 1 месяц.',
    description: 'Выписка пациента',
    category: 'Лечение',
  },
]

class TextMacroManager {
  private macros: Map<string, TextMacro> = new Map()
  private userMacros: TextMacro[] = []

  constructor() {
    this.loadDefaultMacros()
    this.loadUserMacros()
  }

  private loadDefaultMacros() {
    defaultMacros.forEach(macro => {
      this.macros.set(macro.shortcut.toLowerCase(), macro)
    })
  }

  private loadUserMacros() {
    try {
      const stored = localStorage.getItem('textMacros')
      if (stored) {
        this.userMacros = JSON.parse(stored)
        this.userMacros.forEach(macro => {
          this.macros.set(macro.shortcut.toLowerCase(), macro)
        })
      }
    } catch (error) {
      console.error('Failed to load user macros:', error)
    }
  }

  /**
   * Добавляет пользовательский макрос
   */
  addMacro(macro: TextMacro) {
    this.userMacros.push(macro)
    this.macros.set(macro.shortcut.toLowerCase(), macro)
    this.saveUserMacros()
  }

  /**
   * Удаляет пользовательский макрос
   */
  removeMacro(shortcut: string) {
    this.userMacros = this.userMacros.filter(m => m.shortcut !== shortcut)
    this.macros.delete(shortcut.toLowerCase())
    this.saveUserMacros()
  }

  /**
   * Получает все макросы
   */
  getAllMacros(): TextMacro[] {
    return [...defaultMacros, ...this.userMacros]
  }

  /**
   * Получает макросы по категории
   */
  getMacrosByCategory(category: string): TextMacro[] {
    return this.getAllMacros().filter(m => m.category === category)
  }

  /**
   * Ищет макрос по шорткату
   */
  findMacro(shortcut: string): TextMacro | undefined {
    return this.macros.get(shortcut.toLowerCase())
  }

  /**
   * Ищет макросы по частичному совпадению (для автодополнения)
   */
  searchMacros(query: string): TextMacro[] {
    const lowerQuery = query.toLowerCase()
    const results: TextMacro[] = []
    
    this.macros.forEach((macro) => {
      const shortcut = macro.shortcut.toLowerCase()
      const description = (macro.description || '').toLowerCase()
      
      if (shortcut.includes(lowerQuery) || description.includes(lowerQuery)) {
        results.push(macro)
      }
    })
    
    // Сортируем: сначала точные совпадения по шорткату, потом по описанию
    return results.sort((a, b) => {
      const aShortcut = a.shortcut.toLowerCase()
      const bShortcut = b.shortcut.toLowerCase()
      
      if (aShortcut.startsWith(lowerQuery) && !bShortcut.startsWith(lowerQuery)) return -1
      if (!aShortcut.startsWith(lowerQuery) && bShortcut.startsWith(lowerQuery)) return 1
      
      return aShortcut.localeCompare(bShortcut)
    })
  }

  /**
   * Обрабатывает текст и заменяет шорткаты на полный текст
   */
  expandText(text: string): string {
    let result = text
    this.macros.forEach((macro, shortcut) => {
      // Заменяем шорткат на полный текст (с учетом регистра)
      const regex = new RegExp(shortcut.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'), 'gi')
      result = result.replace(regex, macro.text)
    })
    return result
  }

  private saveUserMacros() {
    try {
      localStorage.setItem('textMacros', JSON.stringify(this.userMacros))
    } catch (error) {
      console.error('Failed to save user macros:', error)
    }
  }
}

// Singleton instance
export const textMacroManager = new TextMacroManager()

/**
 * React Hook для использования макросов в компонентах
 */
export function useTextMacros() {
  return {
    macros: textMacroManager.getAllMacros(),
    addMacro: (macro: TextMacro) => textMacroManager.addMacro(macro),
    removeMacro: (shortcut: string) => textMacroManager.removeMacro(shortcut),
    findMacro: (shortcut: string) => textMacroManager.findMacro(shortcut),
    searchMacros: (query: string) => textMacroManager.searchMacros(query),
    expandText: (text: string) => textMacroManager.expandText(text),
    getByCategory: (category: string) => textMacroManager.getMacrosByCategory(category),
  }
}

/**
 * Обработчик для текстовых полей с поддержкой макросов
 * Использование: onKeyDown={(e) => handleMacroKeyDown(e, setValue)}
 */
export function handleMacroKeyDown(
  event: React.KeyboardEvent<HTMLTextAreaElement | HTMLInputElement>,
  setValue: (value: string) => void,
  getValue: () => string
) {
  // Проверяем, что нажат Enter после шортката
  if (event.key === 'Enter' && !event.shiftKey) {
    const value = getValue()
    const lines = value.split('\n')
    const lastLine = lines[lines.length - 1] || ''
    
    // Ищем шорткат в последней строке (поддерживаем и / и .)
    const macro = textMacroManager.findMacro(lastLine.trim())
    
    if (macro) {
      event.preventDefault()
      
      // Заменяем последнюю строку на текст макроса
      lines[lines.length - 1] = macro.text
      const newValue = lines.join('\n')
      setValue(newValue)
      
      // Показываем уведомление (можно заменить на toast)
      console.log(`Макрос "${macro.shortcut}" применен`)
    }
  }
}

/**
 * Извлекает текущий запрос макроса из текста (для автодополнения)
 * Возвращает null, если макрос не найден
 */
export function extractMacroQuery(
  text: string,
  cursorPosition: number
): { query: string; startPosition: number } | null {
  // Находим начало текущей строки
  const textBeforeCursor = text.substring(0, cursorPosition)
  const lines = textBeforeCursor.split('\n')
  const currentLine = lines[lines.length - 1] || ''
  
  // Ищем триггеры: / или .
  const slashIndex = currentLine.lastIndexOf('/')
  const dotIndex = currentLine.lastIndexOf('.')
  
  let triggerIndex = -1
  let triggerChar = ''
  
  if (slashIndex > dotIndex) {
    triggerIndex = slashIndex
    triggerChar = '/'
  } else if (dotIndex > slashIndex) {
    triggerIndex = dotIndex
    triggerChar = '.'
  }
  
  if (triggerIndex === -1) {
    return null
  }
  
  // Проверяем, что после триггера нет пробелов (это начало макроса)
  const afterTrigger = currentLine.substring(triggerIndex + 1)
  if (afterTrigger.includes(' ') || afterTrigger.includes('\t')) {
    return null
  }
  
  const query = afterTrigger.trim()
  const startPosition = textBeforeCursor.length - afterTrigger.length
  
  return { query, startPosition }
}

