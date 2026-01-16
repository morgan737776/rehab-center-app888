/**
 * Экспорты всех компонентов улучшений UX для блока ЕМИАС
 * 
 * Все компоненты для максимального улучшения функционала и удобства
 * работы врачей в клинической системе
 */

// Макросы и шаблоны (Quick Text)
export { QuickTextMacros } from './QuickTextMacros'
export type { QuickTextTemplate } from './QuickTextMacros'
export { NORMAL_FINDINGS_TEMPLATES, SUBJECTIVE_TEMPLATES } from './QuickTextMacros'

// Автозамена макросов
export { TextAutoComplete } from './TextAutoComplete'

// Динамический импорт витальных показателей
export { VitalSignsImporter } from './VitalSignsImporter'
export type { VitalSigns } from './VitalSignsImporter'

// Интеллектуальные подсказки (Order Sets)
export { OrderSets } from './OrderSets'
export type { OrderSet, OrderSetItem } from './OrderSets'
export { DIAGNOSIS_ORDER_SETS } from './OrderSets'

// Голосовой ввод (Voice-to-Text)
export { VoiceInput } from './VoiceInput'

// Визуальные редакторы (Body Map)
export { BodyMap } from './BodyMap'
export type { BodyAnnotation } from './BodyMap'

// Клинические калькуляторы
export { ClinicalCalculators } from './ClinicalCalculators'
export type { CalculatorResult } from './ClinicalCalculators'

// Автосохранение черновиков
export { DraftRestoreDialog } from './DraftRestoreDialog'
export { useAutoSave } from '../../hooks/useAutoSave'

// Сравнение в динамике (Diff View)
export { DocumentDiffView } from './DocumentDiffView'
export type { DocumentField } from './DocumentDiffView'

