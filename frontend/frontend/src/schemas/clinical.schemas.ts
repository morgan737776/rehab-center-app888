import { z } from 'zod'

/**
 * Схема валидации для редактирования клинического документа
 */
export const clinicalDocumentSchema = z.object({
  title: z
    .string()
    .min(1, 'Название документа обязательно для заполнения')
    .max(500, 'Название документа не должно превышать 500 символов')
    .trim(),
  
  textContent: z
    .string()
    .max(50000, 'Содержимое документа не должно превышать 50000 символов')
    .optional()
    .or(z.literal('')),
  
  examinationDate: z
    .string()
    .regex(/^\d{4}-\d{2}-\d{2}$/, 'Дата должна быть в формате ГГГГ-ММ-ДД')
    .refine(
      (date) => {
        const parsed = new Date(date)
        return !isNaN(parsed.getTime())
      },
      { message: 'Некорректная дата' }
    ),
})

/**
 * Тип для формы редактирования клинического документа
 */
export type ClinicalDocumentInput = z.infer<typeof clinicalDocumentSchema>

