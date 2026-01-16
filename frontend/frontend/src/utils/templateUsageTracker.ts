/**
 * Утилита для отслеживания использования шаблонов документов
 * Сохраняет статистику в localStorage для отображения последних и часто используемых шаблонов
 */

interface TemplateUsage {
  templateId: string
  templateType: 'smart' | 'document'
  lastUsed: string // ISO date string
  useCount: number
}

const STORAGE_KEY = 'template-usage-stats'

/**
 * Получить статистику использования шаблонов
 */
export function getTemplateUsageStats(): Record<string, TemplateUsage> {
  try {
    const stored = localStorage.getItem(STORAGE_KEY)
    if (!stored) return {}
    return JSON.parse(stored)
  } catch (error) {
    console.error('Error reading template usage stats:', error)
    return {}
  }
}

/**
 * Записать использование шаблона
 */
export function recordTemplateUsage(templateId: string, templateType: 'smart' | 'document'): void {
  try {
    const stats = getTemplateUsageStats()
    const key = `${templateType}-${templateId}`
    
    const existing = stats[key]
    if (existing) {
      stats[key] = {
        ...existing,
        lastUsed: new Date().toISOString(),
        useCount: existing.useCount + 1,
      }
    } else {
      stats[key] = {
        templateId,
        templateType,
        lastUsed: new Date().toISOString(),
        useCount: 1,
      }
    }
    
    localStorage.setItem(STORAGE_KEY, JSON.stringify(stats))
  } catch (error) {
    console.error('Error recording template usage:', error)
  }
}

/**
 * Получить статистику для конкретного шаблона
 */
export function getTemplateUsage(templateId: string, templateType: 'smart' | 'document'): TemplateUsage | null {
  const stats = getTemplateUsageStats()
  const key = `${templateType}-${templateId}`
  return stats[key] || null
}

/**
 * Очистить статистику (для тестирования)
 */
export function clearTemplateUsageStats(): void {
  try {
    localStorage.removeItem(STORAGE_KEY)
  } catch (error) {
    console.error('Error clearing template usage stats:', error)
  }
}

