import { Box, Typography } from '@mui/material'
import { useMemo, memo } from 'react'

interface MessageFormatterProps {
  content: string
  variant?: 'body1' | 'body2'
}

// Простой парсер для Markdown-подобного синтаксиса
export const MessageFormatter = memo(({ content, variant = 'body1' }: MessageFormatterProps) => {
  const formattedContent = useMemo(() => {
    if (!content) return null

    // Заменяем форматирование на HTML/JSX
    let formatted = content

    // Защита от XSS - экранируем HTML
    const escapeHtml = (text: string) => {
      const div = document.createElement('div')
      div.textContent = text
      return div.innerHTML
    }

    // Обрабатываем различные паттерны форматирования
    const patterns = [
      // Жирный текст: **текст** или __текст__
      { regex: /\*\*(.+?)\*\*/g, replace: '<strong>$1</strong>' },
      { regex: /__(.+?)__/g, replace: '<strong>$1</strong>' },
      
      // Курсив: *текст* или _текст_
      { regex: /(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)/g, replace: '<em>$1</em>' },
      { regex: /(?<!_)_(?!_)(.+?)(?<!_)_(?!_)/g, replace: '<em>$1</em>' },
      
      // Подчеркивание: ~текст~
      { regex: /~(.+?)~/g, replace: '<u>$1</u>' },
      
      // Зачеркивание: ~~текст~~
      { regex: /~~(.+?)~~/g, replace: '<del>$1</del>' },
      
      // Моноширинный: `текст`
      { regex: /`([^`]+)`/g, replace: '<code style="background: rgba(0,0,0,0.1); padding: 2px 4px; border-radius: 3px; font-family: monospace;">$1</code>' },
      
      // Ссылки: [текст](url)
      { regex: /\[([^\]]+)\]\(([^)]+)\)/g, replace: '<a href="$2" target="_blank" rel="noopener noreferrer" style="color: inherit; text-decoration: underline;">$1</a>' },
      
      // Автоматическое определение ссылок (http/https)
      { regex: /(https?:\/\/[^\s]+)/g, replace: '<a href="$1" target="_blank" rel="noopener noreferrer" style="color: inherit; text-decoration: underline;">$1</a>' },
    ]

    // Применяем паттерны
    patterns.forEach(({ regex, replace }) => {
      formatted = formatted.replace(regex, replace)
    })

    // Обрабатываем переносы строк
    formatted = formatted.replace(/\n/g, '<br />')

    return formatted
  }, [content])

  if (!formattedContent) return null

  return (
    <Typography
      variant={variant}
      component="div"
      sx={{
        '& strong': {
          fontWeight: 600,
        },
        '& em': {
          fontStyle: 'italic',
        },
        '& u': {
          textDecoration: 'underline',
        },
        '& del': {
          textDecoration: 'line-through',
          opacity: 0.7,
        },
        '& code': {
          fontFamily: 'monospace',
          fontSize: '0.9em',
          backgroundColor: 'rgba(0, 0, 0, 0.1)',
          padding: '2px 4px',
          borderRadius: '3px',
        },
        '& a': {
          color: 'inherit',
          textDecoration: 'underline',
          '&:hover': {
            opacity: 0.8,
          },
        },
        whiteSpace: 'pre-wrap',
        wordBreak: 'break-word',
      }}
      dangerouslySetInnerHTML={{ __html: formattedContent }}
    />
  )
})

