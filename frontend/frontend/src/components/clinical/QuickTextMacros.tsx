import React from 'react'
import { Button, ButtonGroup, Tooltip, IconButton } from '@mui/material'
import { InsertDriveFile as TemplateIcon, ContentCopy as CopyIcon } from '@mui/icons-material'

/**
 * Макросы и шаблоны текста для быстрого ввода в клинических документах
 * Фича "Quick Text" - кнопки "Норма" для каждого раздела SOAP
 */

export interface QuickTextTemplate {
  id: string
  label: string
  text: string
  category: 'subjective' | 'objective' | 'assessment' | 'plan' | 'vitals' | 'custom'
  section?: string // Специфичный раздел (например, 'respiratory', 'cardiovascular', 'abdomen')
}

// Стандартные шаблоны "Норма" для разных разделов
export const NORMAL_FINDINGS_TEMPLATES: Record<string, QuickTextTemplate[]> = {
  respiratory: [
    {
      id: 'respiratory-normal',
      label: 'Норма (Дыхание)',
      text: 'Дыхание через нос свободное. ЧДД 16-18 в мин. Перкуторно: легочный звук ясный над всеми полями. Аускультативно: дыхание везикулярное, хрипов нет.',
      category: 'objective',
      section: 'respiratory',
    },
  ],
  cardiovascular: [
    {
      id: 'cardiovascular-normal',
      label: 'Норма (Сердце)',
      text: 'Тоны сердца ясные, ритмичные. ЧСС 60-80 уд/мин. Шумов нет. АД в пределах нормы. Пульс удовлетворительного наполнения и напряжения.',
      category: 'objective',
      section: 'cardiovascular',
    },
  ],
  abdomen: [
    {
      id: 'abdomen-normal',
      label: 'Норма (Живот)',
      text: 'Живот мягкий, безболезненный при пальпации во всех отделах. Печень не увеличена. Селезенка не пальпируется. Симптомов раздражения брюшины нет.',
      category: 'objective',
      section: 'abdomen',
    },
  ],
  neurological: [
    {
      id: 'neurological-normal',
      label: 'Норма (Нервная система)',
      text: 'Сознание ясное. Ориентация в пространстве, времени и собственной личности сохранена. Менингеальных симптомов нет. Рефлексы живые, симметричные. Патологических рефлексов нет.',
      category: 'objective',
      section: 'neurological',
    },
  ],
  general: [
    {
      id: 'general-normal',
      label: 'Норма (Общий осмотр)',
      text: 'Состояние удовлетворительное. Сознание ясное. Положение активное. Кожные покровы физиологической окраски, чистые. Отеков нет. Лимфатические узлы не увеличены.',
      category: 'objective',
      section: 'general',
    },
    {
      id: 'general-full-normal',
      label: 'Норма (Полный осмотр)',
      text: `Общее состояние удовлетворительное. Сознание ясное. Положение активное. 
Кожные покровы физиологической окраски, чистые. Видимые слизистые оболочки розовые, влажные. Отеков нет. Лимфатические узлы не увеличены.
Органы дыхания: ЧДД 16-18 в мин. Перкуторно: легочный звук ясный. Аускультативно: дыхание везикулярное, хрипов нет.
Органы кровообращения: Тоны сердца ясные, ритмичные. ЧСС 60-80 уд/мин. Шумов нет. АД в пределах нормы.
Органы пищеварения: Живот мягкий, безболезненный. Печень и селезенка не увеличены.
Мочевыделительная система: Симптом поколачивания отрицательный с обеих сторон.`,
      category: 'objective',
      section: 'general',
    },
  ],
}

// Шаблоны для субъективных данных
export const SUBJECTIVE_TEMPLATES: QuickTextTemplate[] = [
  {
    id: 'complaint-acute-onset',
    label: '.орви',
    text: 'Острое начало, повышение температуры тела, озноб, ломота в теле, слабость, заложенность носа.',
    category: 'subjective',
  },
  {
    id: 'complaint-headache',
    label: '.головная боль',
    text: 'Головная боль диффузного характера, умеренной интенсивности, без четкой локализации. Усиливается при физической нагрузке.',
    category: 'subjective',
  },
  {
    id: 'complaint-chest-pain',
    label: '.боль в груди',
    text: 'Боль в грудной клетке, локализуется в области сердца, иррадиирует в левую руку. Возникает при физической нагрузке, проходит в покое.',
    category: 'subjective',
  },
  {
    id: 'complaint-back-pain',
    label: '.боль в спине',
    text: 'Боль в спине (поясничный отдел), ноющего характера, усиливающаяся при движении и физической нагрузке.',
    category: 'subjective',
  },
  {
    id: 'history-unremarkable',
    label: '.не отягощен',
    text: 'Анамнез не отягощен. Хронических заболеваний нет. Операций и травм не было. Аллергий не выявлено.',
    category: 'subjective',
  },
  {
    id: 'allergies-none',
    label: '.аллергий нет',
    text: 'Аллергических реакций на лекарственные препараты, пищевые продукты и другие вещества не выявлено.',
    category: 'subjective',
  },
  {
    id: 'medications-none',
    label: '.лекарств нет',
    text: 'Постоянную медикаментозную терапию не принимает. Периодически принимает симптоматические препараты по необходимости.',
    category: 'subjective',
  },
]

interface QuickTextMacrosProps {
  category: 'subjective' | 'objective' | 'assessment' | 'plan'
  section?: string
  onInsert: (text: string) => void
  currentValue?: string
}

/**
 * Компонент для вставки макросов и шаблонов текста
 */
export const QuickTextMacros: React.FC<QuickTextMacrosProps> = ({
  category,
  section,
  onInsert,
  currentValue = '',
}) => {
  // Получаем доступные шаблоны в зависимости от категории и раздела
  const getAvailableTemplates = (): QuickTextTemplate[] => {
    if (category === 'objective' && section) {
      return NORMAL_FINDINGS_TEMPLATES[section] || []
    }
    if (category === 'subjective') {
      return SUBJECTIVE_TEMPLATES
    }
    return []
  }

  const templates = getAvailableTemplates()

  if (templates.length === 0) {
    return null
  }

  const handleInsertTemplate = (template: QuickTextTemplate) => {
    if (currentValue && currentValue.trim() !== '') {
      // Если текст уже есть, добавляем шаблон с новой строки
      onInsert(currentValue + '\n\n' + template.text)
    } else {
      // Если текст пустой, просто вставляем шаблон
      onInsert(template.text)
    }
  }

  return (
    <ButtonGroup
      variant="outlined"
      size="small"
      sx={{ mb: 1, flexWrap: 'wrap' }}
      aria-label="Quick text templates"
    >
      {templates.map((template) => (
        <Tooltip key={template.id} title={template.text} placement="top">
          <Button
            startIcon={<TemplateIcon />}
            onClick={() => handleInsertTemplate(template)}
            sx={{ textTransform: 'none' }}
          >
            {template.label}
          </Button>
        </Tooltip>
      ))}
    </ButtonGroup>
  )
}

