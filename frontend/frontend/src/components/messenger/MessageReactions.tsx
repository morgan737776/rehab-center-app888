import { useState, memo } from 'react'
import {
  Box,
  Chip,
  IconButton,
  Popover,
  Paper,
  Stack,
  Tooltip,
  Typography,
} from '@mui/material'
import AddReactionIcon from '@mui/icons-material/AddReaction'
import { EnhancedEmojiPicker } from './EnhancedEmojiPicker'

interface Reaction {
  emoji: string
  userIds: string[]
  count: number
}

interface MessageReactionsProps {
  messageId: string
  currentUserId: string
  reactions?: Reaction[]
  onAddReaction: (messageId: string, emoji: string) => void
  onRemoveReaction: (messageId: string, emoji: string) => void
}

const QUICK_REACTIONS = ['👍', '❤️', '😄', '😮', '😢', '🙏']

export const MessageReactions = memo(({
  messageId,
  currentUserId,
  reactions = [],
  onAddReaction,
  onRemoveReaction,
}: MessageReactionsProps) => {
  const [showPicker, setShowPicker] = useState(false)
  const [anchorEl, setAnchorEl] = useState<HTMLButtonElement | null>(null)

  const handleReactionClick = (emoji: string) => {
    const reaction = reactions.find((r) => r.emoji === emoji)
    if (reaction && reaction.userIds.includes(currentUserId)) {
      onRemoveReaction(messageId, emoji)
    } else {
      onAddReaction(messageId, emoji)
    }
  }

  const handleQuickReaction = (emoji: string) => {
    handleReactionClick(emoji)
  }

  const handleEmojiSelect = (emoji: string) => {
    handleReactionClick(emoji)
    setShowPicker(false)
    setAnchorEl(null)
  }

  return (
    <Box sx={{ mt: 0.5, display: 'flex', flexWrap: 'wrap', gap: 0.5, alignItems: 'center' }}>
      {/* Быстрые реакции */}
      {QUICK_REACTIONS.map((emoji) => {
        const reaction = reactions.find((r) => r.emoji === emoji)
        const isReacted = reaction?.userIds.includes(currentUserId) || false
        const count = reaction?.count || 0

        if (count === 0 && !isReacted) return null

        return (
          <Tooltip
            key={emoji}
            title={
              reaction && reaction.userIds.length > 0
                ? `${reaction.userIds.length} ${reaction.userIds.length === 1 ? 'человек' : 'человек'}`
                : ''
            }
            arrow
          >
            <Chip
              label={`${emoji} ${count > 0 ? count : ''}`}
              size="small"
              onClick={() => handleQuickReaction(emoji)}
              sx={{
                height: 24,
                cursor: 'pointer',
                bgcolor: isReacted ? 'primary.light' : 'action.hover',
                '&:hover': {
                  bgcolor: isReacted ? 'primary.main' : 'action.selected',
                },
                transition: 'all 0.2s',
                fontSize: '0.75rem',
              }}
            />
          </Tooltip>
        )
      })}

      {/* Другие реакции */}
      {reactions
        .filter((r) => !QUICK_REACTIONS.includes(r.emoji))
        .map((reaction) => {
          const isReacted = reaction.userIds.includes(currentUserId)
          return (
            <Tooltip
              key={reaction.emoji}
              title={`${reaction.userIds.length} ${reaction.userIds.length === 1 ? 'человек' : 'человек'}`}
              arrow
            >
              <Chip
                label={`${reaction.emoji} ${reaction.count}`}
                size="small"
                onClick={() => handleReactionClick(reaction.emoji)}
                sx={{
                  height: 24,
                  cursor: 'pointer',
                  bgcolor: isReacted ? 'primary.light' : 'action.hover',
                  '&:hover': {
                    bgcolor: isReacted ? 'primary.main' : 'action.selected',
                  },
                  transition: 'all 0.2s',
                  fontSize: '0.75rem',
                }}
              />
            </Tooltip>
          )
        })}

      {/* Кнопка добавления реакции */}
      <Tooltip title="Добавить реакцию">
        <IconButton
          size="small"
          onClick={(e) => {
            setAnchorEl(e.currentTarget)
            setShowPicker(true)
          }}
          sx={{
            width: 24,
            height: 24,
            opacity: 0.6,
            '&:hover': {
              opacity: 1,
              bgcolor: 'action.hover',
            },
          }}
        >
          <AddReactionIcon fontSize="small" />
        </IconButton>
      </Tooltip>

      {/* Эмодзи-пикер для реакций */}
      {showPicker && (
        <Popover
          open={showPicker}
          anchorEl={anchorEl}
          onClose={() => {
            setShowPicker(false)
            setAnchorEl(null)
          }}
          anchorOrigin={{
            vertical: 'bottom',
            horizontal: 'left',
          }}
        >
          <Paper sx={{ p: 1 }}>
            <Stack direction="row" spacing={0.5}>
              {QUICK_REACTIONS.map((emoji) => (
                <IconButton
                  key={emoji}
                  size="small"
                  onClick={() => handleQuickReaction(emoji)}
                  sx={{ fontSize: '1.5rem' }}
                >
                  {emoji}
                </IconButton>
              ))}
            </Stack>
            <Box sx={{ mt: 1, borderTop: 1, borderColor: 'divider', pt: 1 }}>
              <EnhancedEmojiPicker onEmojiSelect={handleEmojiSelect} size="small" />
            </Box>
          </Paper>
        </Popover>
      )}
    </Box>
  )
})

