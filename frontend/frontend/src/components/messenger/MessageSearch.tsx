import { useState } from 'react'
import {
  Box,
  TextField,
  InputAdornment,
  IconButton,
  Paper,
  Typography,
  Chip,
  Stack,
  Button,
} from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'
import ClearIcon from '@mui/icons-material/Clear'
import ArrowUpwardIcon from '@mui/icons-material/ArrowUpward'
import ArrowDownwardIcon from '@mui/icons-material/ArrowDownward'
import { Message } from '@/services/messenger.service'

interface MessageSearchProps {
  messages: Message[]
  onSelectMessage: (messageId: string) => void
  onClose: () => void
}

export const MessageSearch = ({ messages, onSelectMessage, onClose }: MessageSearchProps) => {
  const [searchQuery, setSearchQuery] = useState('')
  const [selectedIndex, setSelectedIndex] = useState(-1)

  const filteredMessages = messages.filter((msg) => {
    if (!searchQuery.trim()) return false
    const query = searchQuery.toLowerCase()
    return (
      msg.content.toLowerCase().includes(query) ||
      msg.sender.name.toLowerCase().includes(query) ||
      msg.fileName?.toLowerCase().includes(query)
    )
  })

  const handleNext = () => {
    if (filteredMessages.length === 0) return
    const nextIndex = selectedIndex < filteredMessages.length - 1 ? selectedIndex + 1 : 0
    setSelectedIndex(nextIndex)
    onSelectMessage(filteredMessages[nextIndex].id)
  }

  const handlePrevious = () => {
    if (filteredMessages.length === 0) return
    const prevIndex = selectedIndex > 0 ? selectedIndex - 1 : filteredMessages.length - 1
    setSelectedIndex(prevIndex)
    onSelectMessage(filteredMessages[prevIndex].id)
  }

  return (
    <Paper
      sx={{
        p: 2,
        borderBottom: 1,
        borderColor: 'divider',
        bgcolor: 'background.paper',
      }}
    >
      <Stack direction="row" spacing={1} alignItems="center">
        <TextField
          fullWidth
          size="small"
          placeholder="Поиск по сообщениям..."
          value={searchQuery}
          onChange={(e) => {
            setSearchQuery(e.target.value)
            setSelectedIndex(-1)
          }}
          InputProps={{
            startAdornment: (
              <InputAdornment position="start">
                <SearchIcon fontSize="small" />
              </InputAdornment>
            ),
            endAdornment: searchQuery && (
              <InputAdornment position="end">
                <IconButton size="small" onClick={() => setSearchQuery('')}>
                  <ClearIcon fontSize="small" />
                </IconButton>
              </InputAdornment>
            ),
          }}
          autoFocus
        />
        {filteredMessages.length > 0 && (
          <>
            <Chip
              label={`${selectedIndex + 1} / ${filteredMessages.length}`}
              size="small"
              variant="outlined"
            />
            <IconButton size="small" onClick={handlePrevious} disabled={filteredMessages.length === 0}>
              <ArrowUpwardIcon fontSize="small" />
            </IconButton>
            <IconButton size="small" onClick={handleNext} disabled={filteredMessages.length === 0}>
              <ArrowDownwardIcon fontSize="small" />
            </IconButton>
          </>
        )}
        <Button size="small" onClick={onClose}>
          Закрыть
        </Button>
      </Stack>
      {searchQuery && filteredMessages.length === 0 && (
        <Typography variant="caption" color="text.secondary" sx={{ mt: 1, display: 'block' }}>
          Сообщения не найдены
        </Typography>
      )}
    </Paper>
  )
}

