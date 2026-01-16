import { useState } from 'react'
import { Paper, Box, IconButton, Popover, Grid } from '@mui/material'
import EmojiEmotionsIcon from '@mui/icons-material/EmojiEmotions'

const EMOJI_CATEGORIES = {
  smileys: ['😀', '😃', '😄', '😁', '😆', '😅', '😂', '🤣', '😊', '😇', '🙂', '🙃', '😉', '😌', '😍', '🥰', '😘', '😗', '😙', '😚', '😋', '😛', '😝', '😜', '🤪', '🤨', '🧐', '🤓', '😎', '🤩', '🥳'],
  gestures: ['👋', '🤚', '🖐', '✋', '🖖', '👌', '🤌', '🤏', '✌️', '🤞', '🤟', '🤘', '🤙', '👈', '👉', '👆', '🖕', '👇', '☝️', '👍', '👎', '✊', '👊', '🤛', '🤜', '👏', '🙌', '👐', '🤲', '🤝', '🙏'],
  hearts: ['❤️', '🧡', '💛', '💚', '💙', '💜', '🖤', '🤍', '🤎', '💔', '❣️', '💕', '💞', '💓', '💗', '💖', '💘', '💝', '💟'],
  objects: ['📱', '📲', '💻', '⌨️', '🖥️', '🖨️', '🖱️', '🖲️', '🕹️', '🗜️', '💾', '💿', '📀'],
  symbols: ['✅', '❌', '❓', '❕', '❗', '⚠️', '🆗', '🆕', '🆓', '🆙', '🆒', '🆔', '🆚', '🉐', '🈹', '🈲', '🉑', '🈸', '🈴', '🈳', '🈺', '🈶', '🈚', '🚫', '🚷', '🚯', '🚱', '🚳', '🚭', '🚬'],
}

export const EmojiPicker = ({ onEmojiSelect }: { onEmojiSelect: (emoji: string) => void }) => {
  const [anchorEl, setAnchorEl] = useState<HTMLButtonElement | null>(null)
  const open = Boolean(anchorEl)

  const handleClick = (event: React.MouseEvent<HTMLButtonElement>) => {
    setAnchorEl(event.currentTarget)
  }

  const handleClose = () => {
    setAnchorEl(null)
  }

  const handleEmojiClick = (emoji: string) => {
    onEmojiSelect(emoji)
    handleClose()
  }

  return (
    <>
      <IconButton onClick={handleClick} size="small" sx={{ color: 'text.secondary' }}>
        <EmojiEmotionsIcon />
      </IconButton>
      <Popover
        open={open}
        anchorEl={anchorEl}
        onClose={handleClose}
        anchorOrigin={{
          vertical: 'top',
          horizontal: 'left',
        }}
        transformOrigin={{
          vertical: 'bottom',
          horizontal: 'left',
        }}
      >
        <Paper sx={{ p: 2, maxWidth: 300, maxHeight: 400, overflow: 'auto' }}>
          {Object.entries(EMOJI_CATEGORIES).map(([category, emojis]) => (
            <Box key={category} sx={{ mb: 2 }}>
              <Box sx={{ fontSize: '0.75rem', color: 'text.secondary', mb: 1, textTransform: 'capitalize' }}>
                {category === 'smileys' ? 'Смайлы' : category === 'gestures' ? 'Жесты' : category === 'hearts' ? 'Сердца' : category === 'objects' ? 'Объекты' : 'Символы'}
              </Box>
              <Grid container spacing={0.5}>
                {emojis.map((emoji, index) => (
                  <Grid item key={`${category}-${emoji}-${index}`}>
                    <IconButton
                      size="small"
                      onClick={() => handleEmojiClick(emoji)}
                      sx={{
                        fontSize: '1.5rem',
                        '&:hover': { bgcolor: 'action.hover' },
                      }}
                    >
                      {emoji}
                    </IconButton>
                  </Grid>
                ))}
              </Grid>
            </Box>
          ))}
        </Paper>
      </Popover>
    </>
  )
}

