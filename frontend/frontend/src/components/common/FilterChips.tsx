import { Box, Chip, alpha, useTheme } from '@mui/material'
import ClearIcon from '@mui/icons-material/Clear'

interface FilterChip {
  label: string
  value: string | boolean | number | null | undefined
  onDelete?: () => void
  color?: 'default' | 'primary' | 'secondary' | 'error' | 'info' | 'success' | 'warning'
}

interface FilterChipsProps {
  chips: FilterChip[]
  onClearAll?: () => void
}

export const FilterChips = ({ chips, onClearAll }: FilterChipsProps) => {
  const theme = useTheme()
  const activeChips = chips.filter(
    (chip) => chip.value !== null && chip.value !== undefined && chip.value !== '' && chip.value !== false
  )

  if (activeChips.length === 0) {
    return null
  }

  return (
    <Box
      sx={{
        display: 'flex',
        flexWrap: 'wrap',
        gap: 1,
        mb: 2,
        p: 1.5,
        borderRadius: 2,
        background: `linear-gradient(135deg, ${alpha(theme.palette.primary.main, 0.05)} 0%, ${alpha(theme.palette.secondary.main, 0.02)} 100%)`,
        border: `1px solid ${alpha(theme.palette.divider, 0.1)}`,
      }}
    >
      {activeChips.map((chip, index) => (
        <Chip
          key={index}
          label={chip.label}
          onDelete={chip.onDelete}
          color={chip.color || 'primary'}
          size="small"
          sx={{
            fontWeight: 500,
            '& .MuiChip-deleteIcon': {
              fontSize: '1rem',
            },
            '&:hover': {
              transform: 'scale(1.05)',
              boxShadow: `0 2px 8px ${alpha(theme.palette.primary.main, 0.2)}`,
            },
            transition: 'all 0.2s ease',
          }}
        />
      ))}
      {onClearAll && activeChips.length > 1 && (
        <Chip
          label="Очистить все"
          onClick={onClearAll}
          size="small"
          icon={<ClearIcon />}
          sx={{
            fontWeight: 500,
            '&:hover': {
              transform: 'scale(1.05)',
              boxShadow: `0 2px 8px ${alpha(theme.palette.error.main, 0.2)}`,
            },
            transition: 'all 0.2s ease',
          }}
        />
      )}
    </Box>
  )
}

