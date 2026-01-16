import React from 'react';
import {
  Box,
  Typography,
  Paper,
  List,
  ListItem,
  ListItemText,
  Chip,
  Alert,
  CircularProgress,
  Divider,
} from '@mui/material';
import { IcfSuggestionDto, LinkStrength } from '@/types/rehab';

interface IcfSuggestionPanelProps {
  suggestions: IcfSuggestionDto[];
  loading?: boolean;
  onSelect?: (suggestion: IcfSuggestionDto) => void;
  title?: string;
}

export const IcfSuggestionPanel: React.FC<IcfSuggestionPanelProps> = ({
  suggestions,
  loading = false,
  onSelect,
  title = 'Рекомендуемые МКФ коды',
}) => {
  const getStrengthColor = (strength: LinkStrength): 'primary' | 'default' | 'secondary' => {
    switch (strength) {
      case LinkStrength.High:
        return 'primary';
      case LinkStrength.Medium:
        return 'default';
      case LinkStrength.Low:
        return 'secondary';
      default:
        return 'default';
    }
  };

  const getStrengthLabel = (strength: LinkStrength): string => {
    switch (strength) {
      case LinkStrength.High:
        return 'Высокая';
      case LinkStrength.Medium:
        return 'Средняя';
      case LinkStrength.Low:
        return 'Низкая';
      default:
        return '';
    }
  };

  if (loading) {
    return (
      <Paper sx={{ p: 2 }}>
        <Box sx={{ display: 'flex', justifyContent: 'center', alignItems: 'center', minHeight: 100 }}>
          <CircularProgress />
        </Box>
      </Paper>
    );
  }

  if (suggestions.length === 0) {
    return (
      <Paper sx={{ p: 2 }}>
        <Alert severity="info">Подсказки МКФ кодов не найдены</Alert>
      </Paper>
    );
  }

  return (
    <Paper sx={{ p: 2 }}>
      <Typography variant="h6" gutterBottom>
        {title}
      </Typography>
      <Typography variant="caption" color="text.secondary" gutterBottom>
        На основе диагнозов пациента
      </Typography>
      <Divider sx={{ my: 2 }} />
      <List>
        {suggestions.map((suggestion, index) => (
          <ListItem
            key={suggestion.icfCodeId}
            button={!!onSelect}
            onClick={onSelect ? () => onSelect(suggestion) : undefined}
            sx={{
              borderLeft: `3px solid ${
                suggestion.strength === LinkStrength.High
                  ? '#1976d2'
                  : suggestion.strength === LinkStrength.Medium
                  ? '#757575'
                  : '#9e9e9e'
              }`,
              mb: 1,
              '&:hover': onSelect ? { bgcolor: 'action.hover' } : {},
            }}
          >
            <ListItemText
              primary={
                <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, mb: 0.5 }}>
                  <Typography variant="subtitle1" fontWeight="bold">
                    {suggestion.code}
                  </Typography>
                  <Chip
                    label={getStrengthLabel(suggestion.strength)}
                    size="small"
                    color={getStrengthColor(suggestion.strength)}
                  />
                  {suggestion.category && (
                    <Chip label={`Категория: ${suggestion.category}`} size="small" variant="outlined" />
                  )}
                </Box>
              }
              secondary={
                <Box>
                  <Typography variant="body2" color="text.primary">
                    {suggestion.description}
                  </Typography>
                  {suggestion.clinicalContext && (
                    <Typography variant="caption" color="text.secondary" sx={{ mt: 0.5, display: 'block' }}>
                      Контекст: {suggestion.clinicalContext}
                    </Typography>
                  )}
                  {suggestion.usageCount > 0 && (
                    <Typography variant="caption" color="text.secondary" sx={{ display: 'block', mt: 0.5 }}>
                      Использовано: {suggestion.usageCount} раз
                    </Typography>
                  )}
                </Box>
              }
            />
          </ListItem>
        ))}
      </List>
    </Paper>
  );
};



