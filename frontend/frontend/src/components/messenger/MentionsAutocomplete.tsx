import { useState, useMemo } from 'react'
import { Autocomplete, TextField, Box, Typography, Avatar, Chip } from '@mui/material'

interface User {
  id: string
  name: string
  email: string
  avatar?: string
}

interface MentionsAutocompleteProps {
  users: User[]
  value: string
  onChange: (value: string) => void
  onKeyPress?: (e: React.KeyboardEvent) => void
  placeholder?: string
  multiline?: boolean
  maxRows?: number
}

export const MentionsAutocomplete = ({
  users,
  value,
  onChange,
  onKeyPress,
  placeholder = 'Введите сообщение...',
  multiline = true,
  maxRows = 4,
}: MentionsAutocompleteProps) => {
  const [showSuggestions, setShowSuggestions] = useState(false)
  const [mentionQuery, setMentionQuery] = useState('')
  const [cursorPosition, setCursorPosition] = useState(0)

  // Определяем, находится ли курсор внутри упоминания
  const isInMention = useMemo(() => {
    const textBeforeCursor = value.substring(0, cursorPosition)
    const match = textBeforeCursor.match(/@(\w*)$/)
    if (match) {
      setMentionQuery(match[1])
      return true
    }
    return false
  }, [value, cursorPosition])

  // Фильтруем пользователей по запросу
  const filteredUsers = useMemo(() => {
    if (!mentionQuery) return users.slice(0, 5)
    return users
      .filter((user) =>
        user.name.toLowerCase().includes(mentionQuery.toLowerCase()) ||
        user.email.toLowerCase().includes(mentionQuery.toLowerCase())
      )
      .slice(0, 5)
  }, [users, mentionQuery])

  const handleTextChange = (newValue: string) => {
    onChange(newValue)
  }

  const handleMentionSelect = (user: User) => {
    const textBeforeCursor = value.substring(0, cursorPosition)
    const textAfterCursor = value.substring(cursorPosition)
    const beforeMention = textBeforeCursor.replace(/@\w*$/, '')
    const newValue = `${beforeMention}@${user.name} ${textAfterCursor}`
    onChange(newValue)
    setShowSuggestions(false)
    setMentionQuery('')
  }

  return (
    <Box sx={{ position: 'relative', width: '100%' }}>
      <TextField
        fullWidth
        multiline={multiline}
        maxRows={maxRows}
        value={value}
        onChange={(e) => {
          handleTextChange(e.target.value)
          setCursorPosition(e.target.selectionStart || 0)
        }}
        onKeyPress={onKeyPress}
        onSelect={(e) => {
          const target = e.target as HTMLInputElement
          setCursorPosition(target.selectionStart || 0)
        }}
        placeholder={placeholder}
        sx={{
          '& .MuiInputBase-root': {
            alignItems: 'flex-start',
          },
        }}
      />
      
      {/* Подсказки для упоминаний */}
      {isInMention && filteredUsers.length > 0 && (
        <Paper
          sx={{
            position: 'absolute',
            bottom: '100%',
            left: 0,
            right: 0,
            mb: 1,
            maxHeight: 200,
            overflow: 'auto',
            zIndex: 1000,
            boxShadow: 3,
          }}
        >
          {filteredUsers.map((user) => (
            <Box
              key={user.id}
              onClick={() => handleMentionSelect(user)}
              sx={{
                p: 1.5,
                cursor: 'pointer',
                display: 'flex',
                alignItems: 'center',
                gap: 1,
                '&:hover': {
                  bgcolor: 'action.hover',
                },
              }}
            >
              <Avatar sx={{ width: 32, height: 32 }}>
                {user.name.charAt(0).toUpperCase()}
              </Avatar>
              <Box sx={{ flex: 1 }}>
                <Typography variant="body2">{user.name}</Typography>
                <Typography variant="caption" color="text.secondary">
                  {user.email}
                </Typography>
              </Box>
            </Box>
          ))}
        </Paper>
      )}
    </Box>
  )
}

